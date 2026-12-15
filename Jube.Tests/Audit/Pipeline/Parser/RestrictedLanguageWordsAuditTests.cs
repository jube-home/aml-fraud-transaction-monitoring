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

using System.Linq;
using FluentAssertions;
using Jube.Parser.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Parser
{
    [Trait("Category", "Unit")]
    public sealed class RestrictedLanguageWordsAuditTests
    {
        [Theory]
        [InlineData("Return True AndAlso True", "AndAlso")]
        [InlineData("Return True OrElse True", "OrElse")]
        [InlineData("Return True Xor True", "Xor")]
        [InlineData("Return 4 Mod 2 = 0", "Mod")]
        [InlineData("Return Matched Is Nothing", "Is")]
        [InlineData("Return \"a\" Like \"a\"", "Like")]
        [InlineData("Dim x As Integer = 1", "Dim")]
        [InlineData("Return 2 ^ 2 = 4", "^")]
        [InlineData("Return New String(\"a\", 3) = \"aaa\"", "New")]
        [InlineData("Return True : Return False", ":")]
        [InlineData("Return True ' note", "'")]
        [InlineData("Return 4 \\ 2 = 2", "\\")]
        [InlineData("Return {1}.Length = 1", "{1}")]
        [InlineData("Return True;", "True;")]
        public void AVisualBasicWordOutsideTheAllowListIsRefusedAtTheFirstOccurrence(string rule, string token)
        {
            var parser = new Jube.Parser.Parser(TestLog.NoOp, []);

            var errors = parser
                .Parse(new ParsedRule { ErrorSpans = [], OriginalRuleText = rule, ParsedRuleText = rule })
                .ErrorSpans;

            errors.Should().NotBeEmpty();
            errors.Should().OnlyContain(e => e.Code == "RestrictedToken");
            errors[0].Message.Should()
                .Be($"Line 1: Security restricted token '{token}'  has been discovered in user code.");
        }

        [Fact]
        public void ALineIndentedWithATabIsNotSplitOnTheTabSoTheTabbedWordIsRefused()
        {
            var parser = new Jube.Parser.Parser(TestLog.NoOp, []);
            const string rule = "\tReturn True";

            var errors = parser
                .Parse(new ParsedRule { ErrorSpans = [], OriginalRuleText = rule, ParsedRuleText = rule })
                .ErrorSpans;

            errors.Should().ContainSingle().Which.Message.Should().Contain("'\tReturn'");
        }

        [Fact]
        public void EveryRefusedRuleReportsOneErrorPerRefusedWordInOrder()
        {
            var parser = new Jube.Parser.Parser(TestLog.NoOp, []);
            const string rule = "Return True AndAlso True OrElse True";

            var errors = parser
                .Parse(new ParsedRule { ErrorSpans = [], OriginalRuleText = rule, ParsedRuleText = rule })
                .ErrorSpans;

            errors.Select(e => e.Message).Should().Equal(
                "Line 1: Security restricted token 'AndAlso'  has been discovered in user code.",
                "Line 1: Security restricted token 'OrElse'  has been discovered in user code.");
        }
    }
}