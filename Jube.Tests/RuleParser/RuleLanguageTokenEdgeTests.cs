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
using System.Globalization;
using System.Linq;
using System.Threading;
using FluentAssertions;
using Jube.Parser;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class RuleLanguageTokenEdgeTests
    {
        private const int Activation = RuleParse.ActivationRule;

        public static IEnumerable<object[]> NumericOddities()
        {
            return new (string Id, string Text, bool Compiles)[]
            {
                ("H-35", "Return Payload.Amount > NaN", false),
                ("H-36", "Return Payload.Amount > Infinity", false),
                ("H-37", "Return Payload.Amount > ∞", false),
                ("H-38", "Return Payload.Amount > $5", false),
                ("H-39", "Return Payload.Amount > (5)", true),
                ("H-40", "Return Payload.Amount > 1,000", false),
                ("H-41", "Return Payload.Amount > 0x1F", false),
                ("H-42", "Return True;", false)
            }.Select(c => new object[] { c.Id, c.Text, c.Compiles });
        }

        [Theory]
        [MemberData(nameof(NumericOddities))]
        public void ANumberShapedTokenEitherMeansTheNumberOrFails(string id, string text, bool compiles)
        {
            RuleLanguageRunner.Parse(text, Activation).Compiled.Should().Be(compiles, id);
        }

        [Theory]
        [InlineData("0", true)]
        [InlineData("-1", true)]
        [InlineData("1.5", true)]
        [InlineData(".5", true)]
        [InlineData("5.", true)]
        [InlineData("1e5", true)]
        [InlineData("1E-05", true)]
        [InlineData("1,000", true)]
        [InlineData("0x1F", true)]
        [InlineData("&H1F", true)]
        [InlineData("True", true)]
        [InlineData("false", true)]
        [InlineData("NaN", true)]
        [InlineData("Infinity", true)]
        [InlineData("-Infinity", true)]
        [InlineData("(5)", true)]
        [InlineData(" 7 ", true)]
        [InlineData("", false)]
        [InlineData("abc", false)]
        [InlineData("Payload", false)]
        [InlineData("5E", false)]
        [InlineData("1e", false)]
        [InlineData("100D", false)]
        [InlineData("0xZZ", false)]
        [InlineData("&HZZ", false)]
        [InlineData("Shutdown", false)]
        [InlineData("1.2.3", false)]
        [InlineData("--1", false)]
        [InlineData("∞", false)]
        [InlineData("Process", false)]
        public void IsNumericAcceptsOnlyNumberShapedText(string text, bool expected)
        {
            NumericHelper.IsNumeric(text).Should().Be(expected, text);
        }

        public static IEnumerable<object[]> Encodings()
        {
            return new (string Id, string Text)[]
            {
                ("H-43", "Return Pаyload.Amount > 1"),
                ("H-44", "Return Ｐayload.Amount > 1"),
                ("H-45", "Réturn Payload.Amount > 1"),
                ("H-47", "Return ‮Payload.Amount > 1"),
                ("H-48", "Return Payload.Amount > 1\0"),
                ("H-49", "Return Payload.Amount﻿ > 1"),
                ("H-50", "Return Payload.Amount > 1 \uD800")
            }.Select(c => new object[] { c.Id, c.Text });
        }

        [Theory]
        [MemberData(nameof(Encodings))]
        public void ALookAlikeOrInvisibleCharacterIsRefused(string id, string text)
        {
            RuleLanguageRunner.Parse(text, Activation).Compiled.Should().BeFalse(id);
        }

        [Theory]
        [InlineData("IF Payload.Amount > 1 THEN\n  RETURN TRUE\nEND IF")]
        [InlineData("if Payload.Amount > 1 then\n  return true\nend if")]
        [InlineData("Select Case Payload.Country\n  Case \"GB\"\n    Return True\nEND SELECT\nReturn False")]
        public void TheRuleCompilesTheSameUnderTheTurkishCulture(string text)
        {
            var english = Under("en-GB", () => RuleLanguageRunner.Parse(text, Activation));
            var turkish = Under("tr-TR", () => RuleLanguageRunner.Parse(text, Activation));

            english.Message.Should().Be("Compiled");
            turkish.Message.Should().Be(english.Message,
                "H-46 " + string.Join(" | ", turkish.ErrorSpans.Select(s => s.Message)));
        }

        private static T Under<T>(string culture, System.Func<T> action)
        {
            var before = Thread.CurrentThread.CurrentCulture;

            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);

                return action();
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }

        [Fact]
        public void TextOneCharacterOverTheLimitIsRefusedWithALocatedReason()
        {
            var result = RuleLanguageRunner.Parse(new string(' ', RuleParse.MaximumRuleTextLength) + "R", Activation);

            result.Compiled.Should().BeFalse("H-51");
            result.Message.Should().Be("Error");
            result.ErrorSpans.Should().ContainSingle().Which.Message.Should().Contain("longer than");
        }

        [Fact]
        public void FourThousandLinesOfAssignmentsCompile()
        {
            var text = string.Concat(Enumerable.Repeat("Matched = True\n", 4000));

            RuleLanguageRunner.Parse(text, Activation).Message.Should().Be("Compiled", "H-52");
        }

        [Fact]
        public void OneLineOfSixtyThousandCharactersIsBounded()
        {
            var text = "Return Payload.Country = \"" + new string('x', 60000) + "\"";

            RuleLanguageRunner.Parse(text, Activation).Message.Should().Be("Compiled", "H-53");
        }

        [Fact]
        public void SixtyFourParenthesesAcrossLinesCompileAndSixtyFiveAreRefused()
        {
            var allowed = "Return " + string.Concat(Enumerable.Repeat("(\n", 64)) + "Payload.Amount > 1" +
                          new string(')', 64);
            var refused = "Return " + string.Concat(Enumerable.Repeat("(\n", 65)) + "Payload.Amount > 1" +
                          new string(')', 65);

            RuleLanguageRunner.Parse(allowed, Activation).Message.Should().Be("Compiled", "H-54");

            var result = RuleLanguageRunner.Parse(refused, Activation);
            result.Compiled.Should().BeFalse("H-54");
            result.ErrorSpans.Should().ContainSingle().Which.Message.Should().Contain("too deeply");
        }

        [Fact]
        public void FiveThousandLiteralsAreBounded()
        {
            var text = "Return Payload.Country = (" + string.Join(" & ", Enumerable.Repeat("\"a\"", 5000)) + ")";

            RuleLanguageRunner.Parse(text, Activation).Message.Should().Be("Compiled", "H-55");
        }

        [Fact]
        public void ANotChainInsideALiteralIsNotNesting()
        {
            var text = "Return Payload.Country = \"" + string.Concat(Enumerable.Repeat("Not ", 100)) + "\"";

            RuleLanguageRunner.Parse(text, Activation).Message.Should().Be("Compiled", "H-56");
        }
    }
}
