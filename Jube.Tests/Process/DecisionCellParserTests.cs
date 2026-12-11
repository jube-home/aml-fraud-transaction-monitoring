/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using FluentAssertions;
using Jube.Process.Guard;
using Jube.Process.Guard.Exceptions;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class DecisionCellParserTests
    {
        [Theory]
        [InlineData("")]
        [InlineData("-")]
        [InlineData(">= 80")]
        [InlineData("<5")]
        [InlineData("\"senior\"")]
        [InlineData("\"a\",\"b\", \"c\"")]
        [InlineData("not(\"a\", \"b\")")]
        [InlineData("[1..10]")]
        [InlineData("(1.5..2.5)")]
        [InlineData("]1..10[")]
        [InlineData("true")]
        [InlineData("null")]
        [InlineData("-3")]
        public void ASimpleUnaryTestIsAccepted(string text)
        {
            var act = () => DecisionCellParser.InputEntry(text);

            act.Should().NotThrow();
        }

        [Theory]
        [InlineData("{a:1}")]
        [InlineData("upper case(\"a\")")]
        [InlineData("a.b")]
        [InlineData("for x in [1,2] return x")]
        [InlineData("score")]
        [InlineData("date(\"2026-01-01\")")]
        [InlineData("${x}")]
        [InlineData("\"${x}\"")]
        [InlineData("1 + 1")]
        [InlineData("[a..b]")]
        [InlineData("[1..]")]
        [InlineData("not(1")]
        [InlineData("1,")]
        [InlineData("'single'")]
        public void AnythingElseInAnInputEntryIsRefused(string text)
        {
            var act = () => DecisionCellParser.InputEntry(text);

            act.Should().Throw<ExpressionRefusedException>();
        }

        [Fact]
        public void AnInputExpressionIsOneVariableAndAnOutputIsOneLiteral()
        {
            var accepted = () =>
            {
                DecisionCellParser.InputExpression("priority");
                DecisionCellParser.Literal("\"standard\"", false);
                DecisionCellParser.Literal("42", false);
                DecisionCellParser.Literal("", true);
                DecisionCellParser.AllowedValues("\"a\",\"b\"");
            };

            accepted.Should().NotThrow();

            foreach (var refused in new[] { "a.b", "a b", "execution", "f(a)", "", "1" })
            {
                var act = () => DecisionCellParser.InputExpression(refused);

                act.Should().Throw<ExpressionRefusedException>(refused);
            }

            foreach (var refused in new[] { "score", "1, 2", "> 1", "{a:1}", "\"a\" + \"b\"", "" })
            {
                var act = () => DecisionCellParser.Literal(refused, false);

                act.Should().Throw<ExpressionRefusedException>(refused);
            }
        }
    }
}
