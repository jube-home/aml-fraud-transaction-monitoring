/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Charts.Datasource.Template;
using Jube.Service.Charts.Datasource.Template.Models;
using Jube.Service.Repository.CaseWorkflowFormValidator;
using Jube.Service.Repository.CaseWorkflowFormValidator.Models;
using Jube.Test.Infrastructure;
using log4net.Core;
using Npgsql;
using Xunit;
using Jube.Test.Service.Repository.CaseWorkflowFormValidator.Models;

namespace Jube.Test.Service.Repository.CaseWorkflowFormValidator
{
    [Trait("Category", "Unit")]
    [Collection("WallClock")]
    public sealed class FormValidatorEngineTests
    {
        private static FormValidatorRule Rule(CaseWorkflowFormValidatorKind kind, string field,
            string? argument1 = null,
            string? argument2 = null, string? sql = null, string? message = null, int id = 1)
        {
            return new FormValidatorRule(id, field, kind, argument1, argument2, sql, message);
        }

        private static Task<List<FormFieldError>> RunAsync(string form, FormValidatorRule rule,
            params (string Name, string Value)[] values)
        {
            return RunAsync(form, [rule], new FormValidatorEngineFakeSql(true), values);
        }

        private static Task<List<FormFieldError>> RunAsync(string form, FormValidatorRule rule,
            FormValidatorEngineFakeSql sql,
            params (string Name, string Value)[] values)
        {
            return RunAsync(form, [rule], sql, values);
        }

        private static Task<List<FormFieldError>> RunAsync(string form, FormValidatorRule[] rules,
            FormValidatorEngineFakeSql sql,
            params (string Name, string Value)[] values)
        {
            var submitted = values.ToDictionary(v => v.Name, v => (string?)v.Value);
            // ReSharper disable once CollectionNeverUpdated.Local
            var roots = new Dictionary<string, object?>();
            var schema = DatasourceTemplate.CompileForm(form);
            var visible = DatasourceTemplate.RenderForm(form, roots, submitted, false).VisibleFields;
            var accepted = values.ToDictionary(v => v.Name, v => v.Value);

            return FormValidatorEngine.ValidateAsync(schema, visible, accepted, rules, "K-1", 42,
                new FormValidatorEngineFakeLookups(), sql, CancellationToken.None);
        }

        [Fact]
        public async Task AStatementTimeoutInASqlRuleLeavesAWarnWithTheRuleFieldAndDurationButNotTheValueAsync()
        {
            using var capture = new Log4NetCapture(typeof(FormValidatorEngine), Level.Warn);
            var timeout = new PostgresException("canceling statement due to statement timeout", "ERROR", "ERROR",
                "57014");

            var errors = await RunAsync("<input name=\"a\">",
                Rule(CaseWorkflowFormValidatorKind.Sql, "a", sql: "select false", id: 77),
                new FormValidatorEngineFakeSql(timeout),
                ("a", "secret-value-123"));

            errors.Should().ContainSingle().Which.Should().Be(new FormFieldError("a", FormValidatorEngine.SqlFailed));

            var warning = capture.At(Level.Warn).Should().ContainSingle().Subject.RenderedMessage;

            warning.Should().Contain("77").And.Contain("'a'").And.Contain("timeout=True")
                .And.Contain("statement timeout").And.Contain(" ms");
            warning.Should().NotContain("secret-value-123");
        }

        [Fact]
        public async Task AClientSideCancellationInASqlRuleIsLoggedAsATimeoutAsync()
        {
            using var capture = new Log4NetCapture(typeof(FormValidatorEngine), Level.Warn);

            await RunAsync("<input name=\"a\">",
                Rule(CaseWorkflowFormValidatorKind.Sql, "a", sql: "select false", id: 5),
                new FormValidatorEngineFakeSql(new OperationCanceledException()), ("a", "x"));

            capture.At(Level.Warn).Should().ContainSingle()
                .Which.RenderedMessage.Should().Contain("timeout=True").And.Contain("client cancellation");
        }

        [Fact]
        public async Task AnotherSqlErrorIsLoggedAsNotATimeoutWithoutTheErrorMessageAsync()
        {
            using var capture = new Log4NetCapture(typeof(FormValidatorEngine), Level.Warn);
            var failure = new PostgresException("invalid input syntax for type integer: \"secret-value-123\"", "ERROR",
                "ERROR", "22P02");

            await RunAsync("<input name=\"a\">",
                Rule(CaseWorkflowFormValidatorKind.Sql, "a", sql: "select false", id: 6),
                new FormValidatorEngineFakeSql(failure), ("a", "secret-value-123"));

            var warning = capture.At(Level.Warn).Should().ContainSingle().Subject.RenderedMessage;

            warning.Should().Contain("timeout=False").And.Contain("22P02");
            warning.Should().NotContain("secret-value-123");
        }

        [Fact]
        public async Task RequiresAValueForARequiredRuleAsync()
        {
            var errors = await RunAsync("<input name=\"a\">", Rule(CaseWorkflowFormValidatorKind.Required, "a"),
                ("b", "x"));

            errors.Should().ContainSingle().Which.Should().Be(new FormFieldError("a", "required"));

            (await RunAsync("<input name=\"a\">", Rule(CaseWorkflowFormValidatorKind.Required, "a"), ("a", "x")))
                .Should().BeEmpty();
        }

        [Fact]
        public async Task RequiresACheckboxToBeTickedWhenItIsRequiredAsync()
        {
            var rule = Rule(CaseWorkflowFormValidatorKind.Required, "ok");

            (await RunAsync("<input type=\"checkbox\" name=\"ok\">", rule, ("ok", "false"))).Should().ContainSingle();
            (await RunAsync("<input type=\"checkbox\" name=\"ok\">", rule, ("ok", "true"))).Should().BeEmpty();
        }

        [Fact]
        public async Task RequiresAValueOnlyWhenTheOtherFieldHasTheNamedValueAsync()
        {
            var rule = Rule(CaseWorkflowFormValidatorKind.RequiredWhen, "detail", "reason", "other");
            const string form = "<input name=\"reason\"><input name=\"detail\">";

            (await RunAsync(form, rule, ("reason", "OTHER"))).Should().ContainSingle().Which.Code.Should()
                .Be("required");
            (await RunAsync(form, rule, ("reason", "fraud"))).Should().BeEmpty();
            (await RunAsync(form, rule, ("reason", "other"), ("detail", "x"))).Should().BeEmpty();
        }

        [Fact]
        public async Task ChecksANumberAgainstTheRangeAndLeavesAnEmptyBoundOpenAsync()
        {
            const string form = "<input type=\"number\" name=\"a\">";

            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Range, "a", "1", "10"), ("a", "11"))).Should()
                .ContainSingle()
                .Which.Code.Should().Be("range");
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Range, "a", "1", "10"), ("a", "10"))).Should()
                .BeEmpty();
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Range, "a", "1", null), ("a", "1000000"))).Should()
                .BeEmpty();
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Range, "a", null, "5"), ("a", "-4"))).Should()
                .BeEmpty();
        }

        [Fact]
        public async Task ChecksADateAgainstTheRangeAsync()
        {
            const string form = "<input type=\"date\" name=\"a\">";
            var rule = Rule(CaseWorkflowFormValidatorKind.Range, "a", "2026-01-01", "2026-12-31");

            (await RunAsync(form, rule, ("a", "2025-12-31"))).Should().ContainSingle();
            (await RunAsync(form, rule, ("a", "2026-06-15"))).Should().BeEmpty();
        }

        [Fact]
        public async Task ChecksTheLengthInCharactersAsync()
        {
            const string form = "<input name=\"a\">";
            var rule = Rule(CaseWorkflowFormValidatorKind.Length, "a", "2", "4");

            (await RunAsync(form, rule, ("a", "x"))).Should().ContainSingle().Which.Code.Should().Be("length");
            (await RunAsync(form, rule, ("a", "xxxxx"))).Should().ContainSingle();
            (await RunAsync(form, rule, ("a", "xxx"))).Should().BeEmpty();
        }

        [Fact]
        public async Task ChecksAPatternAndTreatsABrokenOneAsAFailureAsync()
        {
            const string form = "<input name=\"a\">";

            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Pattern, "a", "^[A-Z]{2}[0-9]{4}$"),
                ("a", "AB1234"))).Should().BeEmpty();
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Pattern, "a", "^[A-Z]{2}[0-9]{4}$"),
                    ("a", "ab1234"))).Should().ContainSingle()
                .Which.Code.Should().Be("pattern");
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Pattern, "a", "(["), ("a", "x"))).Should()
                .ContainSingle();
        }

        [Fact]
        public async Task CannotBeSlowedByACatastrophicPatternAsync()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();

            var errors = await RunAsync("<input name=\"a\">",
                Rule(CaseWorkflowFormValidatorKind.Pattern, "a", "^(a+)+$"),
                ("a", new string('a', 40) + "!"));

            clock.ElapsedMilliseconds.Should().BeLessThan(2000);
            errors.Should().ContainSingle();
        }

        [Fact]
        public async Task ComparesTwoFieldsByTheNamedRelationAsync()
        {
            const string form = "<input type=\"number\" name=\"low\"><input type=\"number\" name=\"high\">";

            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Compare, "low", "lt", "high"), ("low", "9"),
                ("high", "10"))).Should().BeEmpty();
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Compare, "low", "lt", "high"), ("low", "10"),
                    ("high", "10"))).Should().ContainSingle()
                .Which.Code.Should().Be("compare");
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Compare, "low", "le", "high"), ("low", "10"),
                ("high", "10"))).Should().BeEmpty();
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Compare, "low", "ne", "high"), ("low", "10"),
                ("high", "10"))).Should().ContainSingle();
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Compare, "low", "lt", "high"), ("low", "5")))
                .Should().BeEmpty();
        }

        [Fact]
        public async Task ComparesDatesAsDatesAndNumbersAsNumbersAsync()
        {
            (await RunAsync("<input type=\"date\" name=\"a\"><input type=\"date\" name=\"b\">",
                    Rule(CaseWorkflowFormValidatorKind.Compare, "a", "lt", "b"), ("a", "2026-02-01"),
                    ("b", "2026-10-01")))
                .Should().BeEmpty();
            (await RunAsync("<input type=\"number\" name=\"a\"><input type=\"number\" name=\"b\">",
                    Rule(CaseWorkflowFormValidatorKind.Compare, "a", "lt", "b"), ("a", "9"), ("b", "10"))).Should()
                .BeEmpty();
        }

        [Fact]
        public async Task ChecksMembershipOfAListAndADictionaryAsync()
        {
            const string form = "<input name=\"a\">";

            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.InList, "a", "Countries"), ("a", "GB"))).Should()
                .BeEmpty();
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.InList, "a", "Countries"), ("a", "ZZ"))).Should()
                .ContainSingle()
                .Which.Code.Should().Be("list");
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.InDictionary, "a", "Risk"), ("a", "high")))
                .Should().BeEmpty();
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.InDictionary, "a", "Risk"), ("a", "none")))
                .Should().ContainSingle()
                .Which.Code.Should().Be("dictionary");
        }

        [Fact]
        public async Task PassesASqlRuleOnlyWhenTheScalarIsTrueAsync()
        {
            var rule = Rule(CaseWorkflowFormValidatorKind.Sql, "a", sql: "select true");

            (await RunAsync("<input name=\"a\">", rule, new FormValidatorEngineFakeSql(true), ("a", "x"))).Should()
                .BeEmpty();
            (await RunAsync("<input name=\"a\">", rule, new FormValidatorEngineFakeSql(false), ("a", "x"))).Should()
                .ContainSingle()
                .Which.Code.Should().Be("sql");
        }

        [Fact]
        public async Task FailsClosedWhenTheSqlRaisesOrTimesOutAsync()
        {
            var rule = Rule(CaseWorkflowFormValidatorKind.Sql, "a", sql: "select true");

            (await RunAsync("<input name=\"a\">", rule,
                    new FormValidatorEngineFakeSql(new InvalidOperationException("boom")), ("a", "x")))
                .Should().ContainSingle().Which.Code.Should().Be("sqlFailed");
            (await RunAsync("<input name=\"a\">", rule,
                    new FormValidatorEngineFakeSql(new OperationCanceledException()), ("a", "x")))
                .Should().ContainSingle().Which.Code.Should().Be("sqlFailed");
        }

        [Fact]
        public async Task BindsTheValueTheOtherFieldsAndTheCaseToTheSqlAsync()
        {
            var sql = new FormValidatorEngineFakeSql(true);

            await RunAsync("<input name=\"a\"><input name=\"other\">",
                Rule(CaseWorkflowFormValidatorKind.Sql, "a", sql: "select true"),
                sql, ("a", "x"), ("other", "y"));

            sql.Parameters["value"].Should().Be("x");
            sql.Parameters["other"].Should().Be("y");
            sql.Parameters["CaseId"].Should().Be(42);
            sql.Parameters["CaseKeyValue"].Should().Be("K-1");
        }

        [Fact]
        public async Task SkipsAFieldTheTemplateDoesNotShowOrThatIsNotInTheFormAsync()
        {
            const string form =
                "<select name=\"r\"><option value=\"other\">o</option><option value=\"x\">x</option></select><input v-if=\"Form.r == 'other'\" name=\"d\">";

            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Required, "d"), ("r", "x"))).Should().BeEmpty();
            (await RunAsync(form, Rule(CaseWorkflowFormValidatorKind.Required, "d"), ("r", "other"))).Should()
                .ContainSingle();
            (await RunAsync("<input name=\"a\">", Rule(CaseWorkflowFormValidatorKind.Required, "gone"))).Should()
                .BeEmpty();
        }

        [Fact]
        public async Task ReportsOnlyTheFirstFailureOfAFieldAsync()
        {
            var errors = await RunAsync("<input name=\"a\">", [
                Rule(CaseWorkflowFormValidatorKind.Length, "a", "5", null, id: 1),
                Rule(CaseWorkflowFormValidatorKind.Pattern, "a", "^z+$", id: 2)
            ], new FormValidatorEngineFakeSql(true), ("a", "x"));

            errors.Should().ContainSingle().Which.Code.Should().Be("length");
        }

        [Fact]
        public async Task CarriesTheAuthoredMessageAsync()
        {
            var errors = await RunAsync("<input name=\"a\">",
                Rule(CaseWorkflowFormValidatorKind.Required, "a", message: "Say why."));

            errors.Should().ContainSingle().Which.Message.Should().Be("Say why.");
        }

        [Fact]
        public async Task TestsOneRuleAndTimesItAsync()
        {
            var schema = DatasourceTemplate.CompileForm("<input name=\"a\">");

            var outcome = await FormValidatorEngine.TestAsync(schema,
                Rule(CaseWorkflowFormValidatorKind.Length, "a", "3", null),
                new Dictionary<string, string> { ["a"] = "xx" }, "K", 1, new FormValidatorEngineFakeLookups(),
                new FormValidatorEngineFakeSql(true), CancellationToken.None);

            outcome.Passed.Should().BeFalse();
            outcome.Code.Should().Be("length");
            outcome.Milliseconds.Should().BeGreaterThanOrEqualTo(0);
        }
    }
}