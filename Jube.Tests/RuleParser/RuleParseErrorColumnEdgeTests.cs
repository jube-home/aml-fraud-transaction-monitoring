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
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Parser;
using Jube.Parser.Models;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class RuleParseErrorColumnEdgeTests
    {
        private static string[] Lines(string text)
        {
            return Regex.Split(text, "\r\n|\r|\n");
        }

        private static string Covered(string text, ErrorSpan span)
        {
            var line = Lines(text)[span.Line];

            return line[span.Column!.Value..span.EndColumn!.Value];
        }

        public static IEnumerable<object[]> Prefixes()
        {
            return new (string Id, string Text)[]
            {
                ("I-15", "If Payload.Amount > 0 Then\n   Return Tru\nEnd If"),
                ("I-16", "If Payload.Amount > 0 Then\n   Return Payload.Amount > 1 AND Tru\nEnd If"),
                ("I-17",
                    "If Payload.Amount > 0 Then\n   Return Payload.Amount > 1 AND Payload.Country = \"GB\" AND Payload.Count > 1 AND Tru\nEnd If"),
                ("I-18",
                    "If Payload.Amount > 0 Then\n   Return Payload.Amount > 1 AND Payload.Amount < 5 AND Tru\nEnd If"),
                ("I-19", "If Payload.Country = “G” Then\n   Return Payload.Country = “G” AND Tru\nEnd If"),
                ("I-20", "If Payload.Country = \"💳\" Then\n   Return Payload.Country = \"💳\" AND Tru\nEnd If"),
                ("I-21", "If Payload.Country = \"żółć\" Then\n   Return Payload.Country = \"żółć\" AND Tru\nEnd If"),
                ("I-22", "If Payload.Amount > 0 Then\r\n   Return Payload.Amount > 1 AND Tru\r\nEnd If"),
                ("I-23", "If Payload.Amount > 0 Then\r   Return Payload.Amount > 1 AND Tru\rEnd If"),
                ("I-24", "If Payload.Amount > 0 AND _\n   Payload.Count > 1 AND Tru Then\n   Return True\nEnd If"),
                ("I-25", "If Payload.Amount > 0 Then\n        Return Payload.Amount > 1 AND Tru\nEnd If"),
                ("I-25b",
                    "If Payload.Country = \"see Payload.Amount now\" Then\n   Return Payload.Amount > 1 AND Tru\nEnd If")
            }.Select(c => new object[] { c.Id, c.Text });
        }

        [Theory]
        [MemberData(nameof(Prefixes))]
        public void TheErrorCoversTheTypedTextWhateverComesBeforeIt(string id, string text)
        {
            var result = RuleLanguageRunner.Parse(text, RuleParse.ActivationRule);

            var spans = result.ErrorSpans.Where(e => e.Message.Contains("'Tru'")).ToList();

            spans.Should().NotBeEmpty(id);

            foreach (var span in spans)
            {
                span.Line.Should().Be(1, id);
                Covered(text, span).Should().Be("Tru", id);
            }
        }

        [Fact]
        public void ATabIndentedLineIsRefusedOnTheTabbedWordAsTyped()
        {
            const string text = "If Payload.Amount > 0 Then\n\tReturn True\nEnd If";

            var span = RuleLanguageRunner.Parse(text, RuleParse.ActivationRule).ErrorSpans
                .Should().Contain(e => e.Code == Jube.Parser.Parser.RestrictedTokenCode).Subject;

            span.Line.Should().Be(1);
            Covered(text, span).Should().Be("\tReturn");
        }

        public static IEnumerable<object[]> OutsideTheWriterLines()
        {
            return new (string Id, int Type, string Text)[]
            {
                ("I-27", RuleParse.ActivationRule, "If Payload.Amount > 1 Then\n  Return True"),
                ("I-28", RuleParse.ActivationRule, "Return Payload.Country = \"abc"),
                ("I-29", RuleParse.ActivationRule, "If Payload.Amount > 1 Then\n  Return True\nEnd If\nEnd If"),
                ("I-30", RuleParse.AbstractionCalculation, "Return \"x\""),
                ("I-31", RuleParse.ActivationRule, "")
            }.Select(c => new object[] { c.Id, c.Type, c.Text });
        }

        [Theory]
        [MemberData(nameof(OutsideTheWriterLines))]
        public void EverySpanIsOnALineTheWriterWrote(string id, int type, string text)
        {
            var result = RuleLanguageRunner.Parse(text, type);
            var lines = Lines(text).Length;

            result.Compiled.Should().BeFalse(id);
            result.ErrorSpans.Should().NotBeEmpty(id);
            result.ErrorSpans.Should().OnlyContain(e => e.Line >= 0 && e.Line < lines, id);
            result.ErrorSpans.Should().NotContain(e => Regex.IsMatch(e.Message, @"^Line (-\d+|0):"), id);
        }

        [Fact]
        public void TheTranslatedStartAndLengthKeepTheirMeaning()
        {
            const string text = "If (Payload.Amount > ) Then\n   Return True\nEnd If";

            var result = RuleLanguageRunner.Parse(text, RuleParse.GatewayRule);
            var span = result.ErrorSpans.Single(e => e.Column != null);

            span.Start.Should().Be(StartOfTheMissingOperand(result.ParsedRuleText));
            span.Length.Should().Be(0);
        }

        private static int StartOfTheMissingOperand(string parsedRuleText)
        {
            return parsedRuleText.IndexOf(") Then", System.StringComparison.Ordinal) -
                   parsedRuleText.IndexOf("If (Data", System.StringComparison.Ordinal);
        }
    }
}