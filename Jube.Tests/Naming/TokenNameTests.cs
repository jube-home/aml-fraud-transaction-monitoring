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

using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Data.Naming;
using Jube.Test.RuleParser;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Naming
{
    [Trait("Category", "Unit")]
    public sealed class TokenNameTests
    {
        [Theory]
        [InlineData("from_date", "from_date")]
        [InlineData("from date", "from_date")]
        [InlineData("  from date  ", "from_date")]
        [InlineData("from-date", "from_date")]
        [InlineData("from.date", "from_date")]
        [InlineData("from'date", "from_date")]
        [InlineData("from\"date", "from_date")]
        [InlineData("from;date", "from_date")]
        [InlineData("from--date", "from__date")]
        [InlineData("from/*date", "from__date")]
        [InlineData("a$b", "a_b")]
        [InlineData("a@b", "a_b")]
        [InlineData("a\tb", "a_b")]
        public void EveryCharacterOutsideTheGrammarBecomesOneUnderscore(string input, string expected)
        {
            TokenName.Escape(input).Should().Be(expected);
        }

        [Theory]
        [InlineData("1st", "_1st")]
        [InlineData("2024", "_2024")]
        [InlineData("٣ أيام", "_٣_أيام")]
        public void ALeadingDigitGainsALeadingUnderscore(string input, string expected)
        {
            TokenName.Escape(input).Should().Be(expected);
        }

        [Theory]
        [InlineData("date_début")]
        [InlineData("تاريخ_البدء")]
        [InlineData("თარიღი")]
        [InlineData("日付")]
        [InlineData("数量1")]
        [InlineData("_private")]
        [InlineData("तारीख")]
        [InlineData("தேதி")]
        [InlineData("วันที่")]
        public void UnicodeLettersMarksAndDigitsAreKept(string input)
        {
            TokenName.Escape(input).Should().Be(input);
            TokenName.IsToken(input).Should().BeTrue();
        }

        [Theory]
        [InlineData("\u093eabc", "_abc")]
        [InlineData("1\u093e", "_1_")]
        [InlineData("_\u093e", "__")]
        [InlineData("a \u093e", "a__")]
        [InlineData("a\u200db", "a_b")]
        public void ACombiningMarkIsKeptOnlyDirectlyAfterALetterOrAnotherMark(string input, string expected)
        {
            TokenName.Escape(input).Should().Be(expected);
        }

        [Fact]
        public void TheGrammarMatchesExactlyTheEscapedForm()
        {
            var whole = new System.Text.RegularExpressions.Regex("^" + TokenName.Grammar + "$");

            foreach (var name in new[] { "तारीख", "தேதி", "วันที่", "_private", "a1" })
            {
                whole.IsMatch(name).Should().BeTrue(name);
            }

            foreach (var name in new[] { "\u093eabc", "_\u093e", "1a", "a b" })
            {
                whole.IsMatch(name).Should().BeFalse(name);
            }
        }

        [Fact]
        public void TheEscapeIsLossy()
        {
            new[] { "a b", "a-b", "a_b", "a.b" }.Select(TokenName.Escape).Distinct().Should().Equal("a_b");
        }

        [Fact]
        public void TheEscapeIsIdempotentOverAGeneratedSet()
        {
            var random = new Random(20261208);
            var alphabet = "aZé日٣3_ -.'\";@$\t 😀ाब\u0301\u200d".EnumerateRunes().Select(r => r.ToString()).ToArray();

            for (var i = 0; i < 2000; i++)
            {
                var text = string.Concat(Enumerable.Range(0, random.Next(0, 12))
                    .Select(_ => alphabet[random.Next(alphabet.Length)]));

                var token = TokenName.Escape(text);

                TokenName.Escape(token).Should().Be(token, $"the escape of '{text}' must be a fixed point");
            }
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AnEmptyResultIsNotAToken(string? input)
        {
            TokenName.Escape(input).Should().BeEmpty();
            TokenName.IsToken(input).Should().BeFalse();
        }

        [Fact]
        public void AnAstralCharacterBecomesOneUnderscore()
        {
            TokenName.Escape("emoji😀name").Should().Be("emoji_name");
            TokenName.Escape("𝐀bc").Should().Be("_bc");
        }

        [Fact]
        public void TheBrowserMirrorAgreesOverTheSharedFixture()
        {
            var path = Path.Combine(BuilderOperatorCatalogueSnapshotTests.VueTestsDirectory(), "..", "..", "naming",
                "__tests__", "tokenNameFixture.json");

            var cases = (JArray)JObject.Parse(File.ReadAllText(path))["cases"]!;

            cases.Should().NotBeEmpty();

            foreach (var item in cases)
            {
                var input = item.Value<string>("input");

                TokenName.Escape(input).Should().Be(item.Value<string>("token"), $"input '{input}'");
            }
        }
    }
}
