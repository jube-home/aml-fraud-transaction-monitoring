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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Dto.Query.Completions;
using Jube.Engine.Exhaustive.Utilities.QueryBuilder;
using Jube.Service.Repository.ExhaustiveSearchInstance;
using Jube.Service.Repository.ExhaustiveSearchInstance.Models;
using Jube.Validations;
using Xunit;

namespace Jube.Test.Service.ExhaustiveSearchInstance
{
    [Trait("Category", "Unit")]
    public sealed class ExhaustiveFilterCompilerTests
    {
        private const string ModelPath = "(\"Json\"-> 'payload' ->> 'Amount')::double precision";
        private const string DatasetPath = "(\"Json\"-> 'values' ->> 'c3')";

        private static readonly CompletionSqlField[] fields =
        [
            new("Payload.Amount", ModelPath, "double"),
            new("Dataset.Country", DatasetPath, "string")
        ];

        private static string Leaf(string id, string op, string value)
        {
            return $"{{\"id\":\"{id}\",\"operator\":\"{op}\",\"value\":{value}}}";
        }

        private static string Group(string condition, params string[] rules)
        {
            return $"{{\"condition\":\"{condition}\",\"rules\":[{string.Join(",", rules)}]}}";
        }

        private static string AmountOver => Leaf("Payload.Amount", "greater", "100.5");

        private static void ShouldBeRefused(string? json)
        {
            var compilation = ExhaustiveFilterCompiler.Compile(json, fields);

            compilation.Outcome.Should().Be(ExhaustiveFilterOutcome.Refused);
            compilation.Sql.Should().BeNull();
            compilation.Tokens.Should().BeNull();
            compilation.Reason.Should().NotBeNullOrWhiteSpace();
        }

        [Fact]
        public void OneRule_CompilesToSqlAndTokensThatPassTheTextChecks()
        {
            var compilation = ExhaustiveFilterCompiler.Compile(Group("AND", AmountOver), fields);

            compilation.Outcome.Should().Be(ExhaustiveFilterOutcome.Compiled);
            compilation.Sql.Should().Be($"({ModelPath} > (@1))");
            compilation.Tokens.Should().Be("[100.5]");
            FilterSqlText.IsAcceptable(compilation.Sql).Should().BeTrue();
            FilterSqlText.IsAcceptableTokens(compilation.Tokens).Should().BeTrue();
        }

        [Fact]
        public void NestedGroups_OverADatasetColumn_CompileAndPassTheTextChecks()
        {
            var json = Group("AND", AmountOver,
                Group("OR", Leaf("Dataset.Country", "equal", "\"GB\""),
                    Leaf("Dataset.Country", "begins_with", "\"F\"")));

            var compilation = ExhaustiveFilterCompiler.Compile(json, fields);

            compilation.Sql.Should()
                .Be($"({ModelPath} > (@1) AND ({DatasetPath} = (@2) OR {DatasetPath} like (@3)))");
            compilation.Tokens.Should().Be("[100.5,\"GB\",\"F%\"]");
            FilterSqlText.IsAcceptable(compilation.Sql).Should().BeTrue();
            FilterSqlText.IsAcceptableTokens(compilation.Tokens).Should().BeTrue();
        }

        [Theory]
        [InlineData("equal")]
        [InlineData("not_equal")]
        [InlineData("less")]
        [InlineData("less_or_equal")]
        [InlineData("greater")]
        [InlineData("greater_or_equal")]
        [InlineData("in")]
        [InlineData("not_in")]
        [InlineData("begins_with")]
        [InlineData("contains")]
        [InlineData("ends_with")]
        public void EveryAllowedOperator_Compiles(string op)
        {
            ExhaustiveFilterCompiler.Compile(Group("AND", Leaf("Dataset.Country", op, "\"GB\"")), fields)
                .Outcome.Should().Be(ExhaustiveFilterOutcome.Compiled);
        }

        [Fact]
        public void ADateLookingString_StaysTheTextTheUserTyped()
        {
            var compilation = ExhaustiveFilterCompiler.Compile(
                Group("AND", Leaf("Dataset.Country", "equal", "\"2026-01-02T03:04:05Z\"")), fields);

            compilation.Tokens.Should().Be("[\"2026-01-02T03:04:05Z\"]");
        }

        [Fact]
        public void AValueCarryingAStatement_IsATokenAndNeverSql()
        {
            const string hostile = "x'; drop table \\\"Archive\\\"; --";

            var compilation = ExhaustiveFilterCompiler.Compile(
                Group("AND", Leaf("Dataset.Country", "equal", $"\"{hostile}\"")), fields);

            compilation.Sql.Should().Be($"({DatasetPath} = (@1))");
            compilation.Tokens.Should().Contain("drop table");
        }

        [Fact]
        public void AGroupWithNoRules_IsEmpty()
        {
            var compilation = ExhaustiveFilterCompiler.Compile(Group("AND"), fields);

            compilation.Outcome.Should().Be(ExhaustiveFilterOutcome.Empty);
            compilation.Sql.Should().BeNull();
        }

        [Theory]
        [InlineData("AND 1=1) OR (")]
        [InlineData("OR 1=1 --")]
        [InlineData("XOR")]
        [InlineData("")]
        public void AHostileCondition_IsRefused(string condition)
        {
            ShouldBeRefused(Group(condition, AmountOver, AmountOver));
        }

        [Fact]
        public void AHostileConditionInANestedGroup_IsRefused()
        {
            ShouldBeRefused(Group("AND", AmountOver, Group("AND 1=1) OR (", AmountOver, AmountOver)));
        }

        [Fact]
        public void AnUnknownOrHostileField_IsRefused()
        {
            ShouldBeRefused(Group("AND", Leaf("Payload.Missing", "equal", "1")));
            ShouldBeRefused(Group("AND", Leaf("Amount') or 1=1 --", "equal", "1")));
        }

        [Theory]
        [InlineData("order")]
        [InlineData("like")]
        [InlineData("= 1 or 1")]
        public void AnOperatorOutsideTheList_IsRefused(string op)
        {
            ShouldBeRefused(Group("AND", Leaf("Dataset.Country", op, "\"GB\"")));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("{not json")]
        [InlineData("[]")]
        [InlineData("null")]
        [InlineData("5")]
        [InlineData("{}")]
        [InlineData("{\"condition\":\"AND\",\"rules\":[null]}")]
        [InlineData("{\"condition\":\"AND\",\"rules\":[{\"condition\":\"AND\",\"rules\":[]}]}")]
        [InlineData("{\"condition\":\"AND\",\"rules\":[{\"id\":\"Payload.Amount\",\"operator\":\"equal\"}]}")]
        [InlineData(
            "{\"condition\":\"AND\",\"rules\":[{\"id\":\"Payload.Amount\",\"operator\":\"equal\",\"value\":\"x\"}]}")]
        [InlineData(
            "{\"condition\":\"AND\",\"not\":true,\"rules\":[{\"id\":\"Payload.Amount\",\"operator\":\"equal\",\"value\":1}]}")]
        public void AMalformedFilter_IsRefused(string? json)
        {
            ShouldBeRefused(json);
        }

        [Fact]
        public void ATreeDeeperThanTen_IsRefused()
        {
            var json = AmountOver;

            for (var i = 0; i < 10; i++)
            {
                json = Group("AND", json);
            }

            ExhaustiveFilterCompiler.Compile(json, fields).Outcome.Should().Be(ExhaustiveFilterOutcome.Compiled);
            ShouldBeRefused(Group("AND", json));
        }

        [Fact]
        public void MoreThanTwoHundredRules_AreRefused()
        {
            ShouldBeRefused(Group("AND", [.. Enumerable.Repeat(AmountOver, 201)]));
        }

        [Fact]
        public void OnlyTheFourBuilderDataTypes_AreOfferedAndTheFirstOfEachNameWins()
        {
            var offered = ExhaustiveFilterFields.ToFields(
            [
                new CompletionsDto { Name = "A", Field = "first", DataType = "string" },
                new CompletionsDto { Name = "A", Field = "second", DataType = "string" },
                new CompletionsDto { Name = "B", Field = "b", DataType = "datetime" },
                new CompletionsDto { Name = "C", Field = "c", DataType = "boolean" }
            ]);

            offered.Should().BeEquivalentTo(new List<CompletionSqlField>
            {
                new("A", "first", "string"),
                new("C", "c", "boolean")
            });
        }
    }
}