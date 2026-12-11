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
using FluentAssertions;
using Jube.Engine.Exhaustive.Utilities.QueryBuilder;
using Jube.Engine.Exhaustive.Utilities.QueryBuilder.Models;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Audit.Features.Exhaustive
{
    [Trait("Category", "Unit")]
    public sealed class FilterParserEdgeTests
    {
        private const string AmountPath = "a.\"Json\"->'payload'->>'Amount'";

        private static readonly CompletionSqlField[] fields = [new("Amount", AmountPath)];

        private static Rule Leaf(string id, string type, string op, object? value, string? field = null)
        {
            return new Rule
            {
                Id = id,
                Field = field ?? id,
                Type = type,
                Operator = op,
                Value = value is null ? null : JToken.FromObject(value)
            };
        }

        private static Rule Group(params Rule[] rules)
        {
            return new Rule { Condition = "AND", Rules = [.. rules] };
        }

        [Fact]
        public void AHostileValueTravelsAsAParameterAndNeverEntersTheSql()
        {
            const string hostile = "1'; drop table \"Archive\";--";

            var parser = ParserJsonToSqlEntityAnalysisModel.CreateForFields(
                Group(Leaf("Amount", "string", "equal", hostile)), fields);

            parser.Sql.Should().Be($"({AmountPath} = (@1))");
            parser.Tokens.Should().ContainSingle().Which.Should().Be(hostile);
            parser.Sql.Should().NotContain("drop");
        }

        [Fact]
        public void AClientControlledFieldNameNeverReplacesTheAllowListedSqlPath()
        {
            const string hostileField = "Amount\" or 1=1 --";

            var parser = ParserJsonToSqlEntityAnalysisModel.CreateForFields(
                Group(Leaf("Amount", "string", "equal", "5", hostileField)), fields);

            parser.Sql.Should().Be($"({AmountPath} = (@1))");
            parser.Sql.Should().NotContain("1=1");
            parser.Tokens.Should().NotContain(hostileField);
        }

        [Fact]
        public void ARuleNamingAFieldOutsideTheAllowListIsRefused()
        {
            var act = () => ParserJsonToSqlEntityAnalysisModel.CreateForFields(
                Group(Leaf("NoSuch", "string", "equal", "5")), fields);

            act.Should().Throw<InvalidOperationException>().WithMessage("Not found NoSuch in completions list.");
        }

        [Fact]
        public void ADatetimeValueIsParsedToUtc()
        {
            var parser = ParserJsonToSqlEntityAnalysisModel.CreateForFields(
                Leaf("Amount", "datetime", "equal", "2026-01-02T03:04:05Z"), fields);

            var token = parser.Tokens.Should().ContainSingle().Which.Should().BeOfType<DateTime>().Subject;
            token.Should().Be(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc));
            token.Kind.Should().Be(DateTimeKind.Utc);
        }

        [Fact]
        public void ADatetimeValueThatDoesNotParseFallsBackToTheCurrentInstant()
        {
            var start = DateTime.UtcNow;

            var parser = ParserJsonToSqlEntityAnalysisModel.CreateForFields(
                Leaf("Amount", "datetime", "equal", "not a date"), fields);

            var end = DateTime.UtcNow;
            var token = parser.Tokens.Should().ContainSingle().Which.Should().BeOfType<DateTime>().Subject;
            token.Should().BeOnOrAfter(start).And.BeOnOrBefore(end);
        }

        [Fact]
        public void ABooleanValueIsParsedAndAnythingElseIsAFormatError()
        {
            var parsed = ParserJsonToSqlEntityAnalysisModel.CreateForFields(
                Leaf("Amount", "boolean", "equal", "true"), fields);

            parsed.Tokens.Should().ContainSingle().Which.Should().Be(true);

            var act = () => ParserJsonToSqlEntityAnalysisModel.CreateForFields(
                Leaf("Amount", "boolean", "equal", "yes"), fields);

            act.Should().Throw<FormatException>();
        }

        [Fact]
        public void AnIntegerValueWithADecimalPointIsAFormatError()
        {
            var act = () => ParserJsonToSqlEntityAnalysisModel.CreateForFields(
                Leaf("Amount", "integer", "equal", "1.5"), fields);

            act.Should().Throw<FormatException>();
        }

        [Fact]
        public void ARuleWithoutAValueProducesNoSqlAndNoToken()
        {
            var parser = ParserJsonToSqlEntityAnalysisModel.CreateForFields(
                Leaf("Amount", "integer", "equal", null), fields);

            parser.Sql.Should().BeNull();
            parser.Tokens.Should().BeEmpty();
        }
    }
}
