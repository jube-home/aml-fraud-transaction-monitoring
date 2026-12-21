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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Parser;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class RuleLanguageAcceptanceTests
    {
        private const int Gateway = RuleParse.GatewayRule;
        private const int Abstraction = RuleParse.AbstractionRule;
        private const int Calculation = RuleParse.AbstractionCalculation;
        private const int Activation = RuleParse.ActivationRule;
        private const int Inline = RuleParse.InlineFunction;
        private const string Over100 = "If Payload.Amount > 100 Then\n  Return True\nEnd If";

        private const string ElseIfChain =
            "If Payload.Amount > 1000 Then\n  Return True\nElseIf Payload.Country = \"GB\" Then\n  Return True\nElse\n  Return False\nEnd If";

        private const string TwoElseIf =
            "If Payload.Amount > 1000 Then\n  Return True\nElseIf Payload.Country = \"GB\" Then\n  Return True\nElseIf Payload.Count > 5 Then\n  Return True\nEnd If\nReturn False";

        private const string NestedThree =
            "If Payload.Amount > 1 Then\n  If Payload.Count > 1 Then\n    If Payload.Country = \"GB\" Then\n      Return True\n    End If\n  End If\nEnd If\nReturn False";

        private const string IfInsideElse =
            "If Payload.Amount > 1000 Then\n  Return False\nElse\n  If Payload.Country = \"GB\" Then\n    Return True\n  End If\nEnd If\nReturn False";

        private const string SelectOnString =
            "Select Case Payload.Country\n  Case \"GB\"\n    Return True\n  Case \"FR\"\n    Return False\n  Case Else\n    Return False\nEnd Select\nReturn False";

        private const string SelectOnInteger =
            "Select Case Payload.Count\n  Case 1\n    Return True\n  Case Else\n    Return False\nEnd Select\nReturn False";

        private const string SelectCaseList =
            "Select Case Payload.Count\n  Case 1, 2, 3\n    Return True\nEnd Select\nReturn False";

        private const string SelectInIf =
            "If Payload.Amount > 1 Then\n  Select Case Payload.Country\n    Case \"GB\"\n      Return True\n  End Select\nEnd If\nReturn False";

        private static readonly string sixtyFourDeep =
            "Return " + new string('(', 64) + "Payload.Amount > 1" + new string(')', 64);

        public static readonly IReadOnlyList<(string Id, int Type, string Text)> Corpus =
        [
            ("A-001", Gateway, Over100),
            ("A-002", Abstraction, Over100),
            ("A-003", Activation, Over100),
            ("A-004", Calculation, "Return Payload.Amount * 2"),
            ("A-005", Inline, "Return Payload.Country"),
            ("A-006", Activation, ElseIfChain),
            ("A-007", Activation, TwoElseIf),
            ("A-008", Activation, NestedThree),
            ("A-009", Activation, IfInsideElse),
            ("A-010", Activation, "If Payload.Amount > 100 Then Return True\nReturn False"),
            ("A-011", Activation, "If Payload.Amount > 100 Then Return True Else Return False"),
            ("A-012", Activation, "Return If(Payload.Amount > 100, True, False)"),
            ("A-013", Activation, SelectOnString),
            ("A-014", Activation, SelectOnInteger),
            ("A-015", Activation, SelectCaseList),
            ("A-016", Activation, SelectInIf),
            ("A-017", Activation, "Return Payload.Amount = 100"),
            ("A-018", Activation, "Return Payload.Amount <> 100"),
            ("A-019", Activation, "Return Payload.Amount < 100"),
            ("A-020", Activation, "Return Payload.Amount <= 100"),
            ("A-021", Activation, "Return Payload.Amount > 100"),
            ("A-022", Activation, "Return Payload.Amount >= 100"),
            ("A-023", Activation, "Return Payload.Count >= 3"),
            ("A-024", Activation, "Return Payload.Country <> \"GB\""),
            ("A-025", Activation, "Return Payload.TxnDate > \"2026-01-01T00:00:00Z\".ToIsoDateTime()"),
            ("A-026", Activation, "Return Payload.Flag"),
            ("A-026b", Activation, "Return Payload.Flag = True"),
            ("A-027", Activation, "Return Payload.Amount > 1 AND Payload.Count > 1"),
            ("A-028", Activation, "Return Payload.Amount > 1 and Payload.Count > 1"),
            ("A-029", Activation, "Return Payload.Amount > 1 And Payload.Count > 1 oR Payload.Flag"),
            ("A-030", Activation, "Return Payload.Flag OR Payload.Amount > 1 AND Payload.Count > 1"),
            ("A-031", Activation, "Return Not Payload.Flag AND Payload.Amount > 1"),
            ("A-032", Activation, "Return (Payload.Amount > 1)"),
            ("A-033", Activation, "Return " + new string('(', 8) + "Payload.Amount > 1" + new string(')', 8)),
            ("A-034", Activation, "Return " + new string('(', 30) + "Payload.Amount > 1" + new string(')', 30)),
            ("A-034b", Activation, sixtyFourDeep),
            ("A-035", Activation, "Return Payload.Amount + 1 > 2 AND Payload.Amount - 1 > 0"),
            ("A-036", Activation, "Return Payload.Amount * 2 > 2 AND Payload.Amount / 2 > 0"),
            ("A-037", Activation, "Return -Payload.Amount < 0"),
            ("A-038", Activation, "Return Payload.Amount > -100"),
            ("A-039", Activation, "Return (Payload.Amount + Payload.Count) * 2 > 10"),
            ("A-040", Activation, "Return Payload.Amount / 0 > 1"),
            ("A-040b", Activation, "Return Payload.Country & \"X\" = \"GBX\""),
            ("A-041", Activation, "If Payload.Amount > 100 AND _\n   Payload.Count > 1 Then\n  Return True\nEnd If"),
            ("A-042", Activation, "If Payload.Amount > 100 AND\n   Payload.Count > 1 Then\n  Return True\nEnd If"),
            ("A-043", Activation, "If (\n  Payload.Amount > 100) Then\n  Return True\nEnd If"),
            ("A-044", Activation, "Return If(Payload.Amount > 100,\n  True, False)"),
            ("A-045", Activation, "If Payload.Amount > 100 Then\r\n  Return True\r\nEnd If"),
            ("A-046", Activation, "If Payload.Amount > 100 Then\r  Return True\rEnd If"),
            ("A-047", Activation, "\n\n" + Over100),
            ("A-048", Activation, Over100 + "\n\n\n"),
            ("A-049", Activation, "If Payload.Amount > 100 Then   \n  Return True   \nEnd If   "),
            ("A-050", Activation, "If Payload.Amount > 100 Then\nReturn True\nEnd If"),
            ("A-051", Activation, "If Payload.Amount > 100 Then\n    Return True\n    End If"),
            ("A-051b", Activation, "        If Payload.Amount > 100 Then\n        Return True\n        End If"),
            ("A-052", Activation, ExactlyTheLimit()),
            ("A-053", Activation, "Return Payload.Country = “GB”"),
            ("A-054", Activation, "Return Payload.Country = \"a\"\"b\""),
            ("A-055", Activation, "Return Payload.Country = \"\""),
            ("A-056", Activation, "Return Payload.Country = \"(a), 'b' #c: _d\""),
            ("A-057", Activation, "Return Payload.Country = \"Return\""),
            ("A-058", Activation, "Return Payload.Country = \"" + new string('x', 5000) + "\""),
            ("A-059", Activation, "Return Payload.Country = \"Zażółć\""),
            ("A-060", Activation, "Return Payload.Country = \"مرحبا\""),
            ("A-061", Activation, "Return Payload.Country = \"💳\""),
            ("A-062", Activation, "Return Payload.Country = \"é\""),
            ("A-063", Activation, "Return Payload.Country = \"‮abc\""),
            ("A-064", Activation, "Return Payload.Country = \"a b\""),
            ("A-065", Activation, "Return Payload.Country.Contains(\"B\")"),
            ("A-066", Activation, "Return Payload.Country.StartsWith(\"G\")"),
            ("A-067", Activation, "Return Payload.Country.EndsWith(\"B\")"),
            ("A-068", Activation, "Return List.HighRiskTerms.Contains(Payload.Country)"),
            ("A-069", Activation, "Return Payload.Annotation.EmailDomain() = \"example.com\""),
            ("A-070", Activation, "Return Payload.Amount.MatchGreater(1).ToBoolean()"),
            ("A-071", Abstraction, "Dim total As Double = Payload.Amount\nMatched = total > 1"),
            ("A-072", Abstraction, "Static seen As Integer\nseen += 1\nMatched = seen > 1"),
            ("A-073", Abstraction, "Cursor.Result = Cursor.Result + Payload.Amount"),
            ("A-074", Abstraction,
                "If Payload.Amount < 1 Then Continue For\nMatched = True\nIf Payload.Amount > 1000 Then Exit For"),
            ("A-075", Activation, "Return Payload.notionalAmount > 1"),
            ("A-076", Activation, "Return Payload.Annotation = \"x\""),
            ("A-077", Activation, "Return Not Payload.Flag"),
            ("A-078", Activation, "Return not(Payload.Flag)")
        ];

        public static readonly IReadOnlyList<(string Id, int Type, string Text, string Payload, bool Expected)>
            Behaviours =
            [
                ("A-001", Gateway, Over100, "Payload.Amount=150", true),
                ("A-001", Gateway, Over100, "Payload.Amount=100", false),
                ("A-003", Activation, Over100, "Payload.Amount=150", true),
                ("A-003", Activation, Over100, "Payload.Amount=100", false),
                ("A-006", Activation, ElseIfChain, "Payload.Amount=1001|Payload.Country=FR", true),
                ("A-006", Activation, ElseIfChain, "Payload.Amount=1|Payload.Country=GB", true),
                ("A-006", Activation, ElseIfChain, "Payload.Amount=1000|Payload.Country=FR", false),
                ("A-007", Activation, TwoElseIf, "Payload.Amount=1|Payload.Country=FR|Payload.Count=6", true),
                ("A-007", Activation, TwoElseIf, "Payload.Amount=1|Payload.Country=FR|Payload.Count=5", false),
                ("A-008", Activation, NestedThree, "Payload.Amount=2|Payload.Count=2|Payload.Country=GB", true),
                ("A-008", Activation, NestedThree, "Payload.Amount=2|Payload.Count=1|Payload.Country=GB", false),
                ("A-009", Activation, IfInsideElse, "Payload.Amount=1|Payload.Country=GB", true),
                ("A-009", Activation, IfInsideElse, "Payload.Amount=1001|Payload.Country=GB", false),
                ("A-010", Activation, "If Payload.Amount > 100 Then Return True\nReturn False", "Payload.Amount=101",
                    true),
                ("A-010", Activation, "If Payload.Amount > 100 Then Return True\nReturn False", "Payload.Amount=100",
                    false),
                ("A-011", Activation, "If Payload.Amount > 100 Then Return True Else Return False",
                    "Payload.Amount=100", false),
                ("A-012", Activation, "Return If(Payload.Amount > 100, True, False)", "Payload.Amount=101", true),
                ("A-013", Activation, SelectOnString, "Payload.Country=GB", true),
                ("A-013", Activation, SelectOnString, "Payload.Country=FR", false),
                ("A-014", Activation, SelectOnInteger, "Payload.Count=1", true),
                ("A-015", Activation, SelectCaseList, "Payload.Count=3", true),
                ("A-015", Activation, SelectCaseList, "Payload.Count=4", false),
                ("A-016", Activation, SelectInIf, "Payload.Amount=2|Payload.Country=GB", true),
                ("A-017", Activation, "Return Payload.Amount = 100", "Payload.Amount=100", true),
                ("A-017", Activation, "Return Payload.Amount = 100", "Payload.Amount=100.0001", false),
                ("A-019", Activation, "Return Payload.Amount < 100", "Payload.Amount=99.999", true),
                ("A-019", Activation, "Return Payload.Amount < 100", "Payload.Amount=100", false),
                ("A-020", Activation, "Return Payload.Amount <= 100", "Payload.Amount=100", true),
                ("A-021", Activation, "Return Payload.Amount > 100", "Payload.Amount=100.001", true),
                ("A-022", Activation, "Return Payload.Amount >= 100", "Payload.Amount=99.99", false),
                ("A-023", Activation, "Return Payload.Count >= 3", "Payload.Count=3", true),
                ("A-023", Activation, "Return Payload.Count >= 3", "Payload.Count=2", false),
                ("A-024", Activation, "Return Payload.Country <> \"GB\"", "Payload.Country=GB", false),
                ("A-025", Activation, "Return Payload.TxnDate > \"2026-01-01T00:00:00Z\".ToIsoDateTime()",
                    "Payload.TxnDate=2026-01-01T00:00:01Z", true),
                ("A-025", Activation, "Return Payload.TxnDate > \"2026-01-01T00:00:00Z\".ToIsoDateTime()",
                    "Payload.TxnDate=2026-01-01T00:00:00Z", false),
                ("A-026", Activation, "Return Payload.Flag", "Payload.Flag=True", true),
                ("A-026b", Activation, "Return Payload.Flag = True", "Payload.Flag=False", false),
                ("A-030", Activation, "Return Payload.Flag OR Payload.Amount > 1 AND Payload.Count > 1",
                    "Payload.Flag=False|Payload.Amount=2|Payload.Count=0", false),
                ("A-030", Activation, "Return Payload.Flag OR Payload.Amount > 1 AND Payload.Count > 1",
                    "Payload.Flag=True|Payload.Amount=0|Payload.Count=0", true),
                ("A-031", Activation, "Return Not Payload.Flag AND Payload.Amount > 1",
                    "Payload.Flag=False|Payload.Amount=2", true),
                ("A-031", Activation, "Return Not Payload.Flag AND Payload.Amount > 1",
                    "Payload.Flag=True|Payload.Amount=2", false),
                ("A-037", Activation, "Return -Payload.Amount < 0", "Payload.Amount=5", true),
                ("A-039", Activation, "Return (Payload.Amount + Payload.Count) * 2 > 10",
                    "Payload.Amount=3|Payload.Count=3", true),
                ("A-040", Activation, "Return Payload.Amount / 0 > 1", "Payload.Amount=5", true),
                ("A-040b", Activation, "Return Payload.Country & \"X\" = \"GBX\"", "Payload.Country=GB", true),
                ("A-054", Activation, "Return Payload.Country = \"a\"\"b\"", "Payload.Country=a\"b", true),
                ("A-055", Activation, "Return Payload.Country = \"\"", "Payload.Country=", true),
                ("A-059", Activation, "Return Payload.Country = \"Zażółć\"", "Payload.Country=Zażółć", true),
                ("A-060", Activation, "Return Payload.Country = \"مرحبا\"", "Payload.Country=مرحبا", true),
                ("A-061", Activation, "Return Payload.Country = \"💳\"", "Payload.Country=💳", true),
                ("A-062", Activation, "Return Payload.Country = \"é\"", "Payload.Country=é", true),
                ("A-063", Activation, "Return Payload.Country = \"‮abc\"", "Payload.Country=‮abc", true),
                ("A-064", Activation, "Return Payload.Country = \"a b\"", "Payload.Country=a b", true),
                ("A-065", Activation, "Return Payload.Country.Contains(\"B\")", "Payload.Country=GB", true),
                ("A-066", Activation, "Return Payload.Country.StartsWith(\"G\")", "Payload.Country=FR", false),
                ("A-068", Activation, "Return List.HighRiskTerms.Contains(Payload.Country)", "Payload.Country=FR",
                    true),
                ("A-068", Activation, "Return List.HighRiskTerms.Contains(Payload.Country)", "Payload.Country=DE",
                    false),
                ("A-070", Activation, "Return Payload.Amount.MatchGreater(1).ToBoolean()", "Payload.Amount=2", true),
                ("A-070", Activation, "Return Payload.Amount.MatchGreater(1).ToBoolean()", "Payload.Amount=1", false),
                ("A-075", Activation, "Return Payload.notionalAmount > 1", "Payload.notionalAmount=2", true),
                ("A-076", Activation, "Return Payload.Annotation = \"x\"", "Payload.Annotation=x", true),
                ("A-077", Activation, "Return Not Payload.Flag", "Payload.Flag=False", true),
                ("A-078", Activation, "Return not(Payload.Flag)", "Payload.Flag=True", false)
            ];

        private static string ExactlyTheLimit()
        {
            const string line = "Matched = Payload.Amount > 1\n";
            var lines = string.Concat(Enumerable.Repeat(line, (RuleParse.MaximumRuleTextLength - 64) / line.Length));

            return lines + new string(' ', RuleParse.MaximumRuleTextLength - lines.Length - 1) + "\n";
        }

        public static IEnumerable<object[]> Compiling()
        {
            return Corpus.Select(c => new object[] { c.Id, c.Type, c.Text });
        }

        public static IEnumerable<object[]> Behaving()
        {
            return Behaviours.Select(b => new object[] { b.Id, b.Type, b.Text, b.Payload, b.Expected });
        }

        [Theory]
        [MemberData(nameof(Compiling))]
        public void TheConstructCompiles(string id, int type, string text)
        {
            var result = RuleLanguageRunner.Parse(text, type);

            result.Message.Should().Be("Compiled", id);
            result.ErrorSpans.Should().BeEmpty(id);
        }

        [Theory]
        [MemberData(nameof(Behaving))]
        public async Task TheConstructBehavesAsWrittenAsync(string id, int type, string text, string payload,
            bool expected)
        {
            var values = payload.Split('|').Select(p => p.Split('=', 2)).ToDictionary(p => p[0], p => p[1]);

            var run = await RuleLanguageRunner.RunAsync(text, type, values);

            run.Error.Should().BeNull(id);
            (run.Value is true).Should().Be(expected, id);
        }

        [Fact]
        public void TheLimitTextIsExactlyTheMaximumLength()
        {
            ExactlyTheLimit().Length.Should().Be(RuleParse.MaximumRuleTextLength);
        }

        [Fact]
        public void TheAbstractionCursorWordsMarkTheRuleAsUsingTheCursor()
        {
            RuleLanguageRunner.Parse("Cursor.Result = Cursor.Result + Payload.Amount", Abstraction).UsesCursor.Should()
                .BeTrue();
            RuleLanguageRunner.Parse("Matched = Payload.Amount > 1", Abstraction).UsesCursor.Should().BeFalse();
        }
    }
}