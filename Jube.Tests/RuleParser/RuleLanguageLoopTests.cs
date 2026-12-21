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
using Jube.Parser;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class RuleLanguageLoopTests
    {
        private static readonly int[] kinds =
        [
            RuleParse.InlineFunction, RuleParse.GatewayRule, RuleParse.AbstractionRule,
            RuleParse.AbstractionCalculation, RuleParse.ActivationRule
        ];

        private static readonly (string Id, string Text, string Word)[] loops =
        [
            ("L-01", "For i = 0 To 1\n  Matched = True\nNext", "For"),
            ("L-02", "For Each x In List.HighRisk\n  Matched = True\nNext", "For"),
            ("L-03", "While True\n  Matched = True\nEnd While", "While"),
            ("L-04", "Do\n  Matched = True\nLoop", "Do"),
            ("L-05", "Do While True\n  Matched = True\nLoop", "Do"),
            ("L-06", "Matched = True\nNext", "Next"),
            ("L-07", "Matched = True\nFor", "For"),
            ("L-08", "If Payload.Amount > 1 Then Exit Do\nMatched = True", "Exit"),
            ("L-09", "If Payload.Amount > 1 Then Exit While\nMatched = True", "Exit"),
            ("L-10", "If Payload.Amount > 1 Then Exit\nFor\nMatched = True", "Exit"),
            ("L-11", "Matched = True\nGoTo Again", "GoTo")
        ];

        public static IEnumerable<object[]> LoopsInEveryKind()
        {
            return kinds.SelectMany(kind => loops.Select(loop => new object[] { loop.Id, kind, loop.Text, loop.Word }));
        }

        public static IEnumerable<object[]> KindsOtherThanAbstraction()
        {
            return kinds.Where(kind => kind != RuleParse.AbstractionRule).Select(kind => new object[] { kind });
        }

        [Theory]
        [MemberData(nameof(LoopsInEveryKind))]
        public void NoRuleKindCanOpenALoopOfItsOwn(string id, int kind, string text, string word)
        {
            var result = RuleLanguageRunner.Parse(text, kind);

            result.Compiled.Should().BeFalse(id);

            var refusals = result.ErrorSpans
                .Where(e => e.Message.Contains("Security restricted token '" + word + "'")).ToList();

            refusals.Should().NotBeEmpty(id);

            foreach (var refusal in refusals)
            {
                refusal.Message.Should().Contain("runs once per record", id);

                if (kind == RuleParse.AbstractionRule)
                {
                    refusal.Message.Should().Contain("Exit For").And.Contain("Continue For");
                }
            }
        }

        [Theory]
        [InlineData("If Payload.Amount > 1 Then Exit For\nMatched = True")]
        [InlineData("If Payload.Amount > 1 Then Continue For\nMatched = True")]
        public void ExitForAndContinueForAreAbstractionRuleWords(string text)
        {
            RuleLanguageRunner.Parse(text, RuleParse.AbstractionRule).Message.Should().Be("Compiled");
        }

        [Theory]
        [MemberData(nameof(KindsOtherThanAbstraction))]
        public void ExitForAndContinueForAreRefusedInEveryOtherKind(int kind)
        {
            foreach (var text in new[]
                     {
                         "If Payload.Amount > 1 Then Exit For\nMatched = True",
                         "If Payload.Amount > 1 Then Continue For\nMatched = True"
                     })
            {
                var result = RuleLanguageRunner.Parse(text, kind);

                result.Compiled.Should().BeFalse(text);
                result.ErrorSpans.Should().Contain(e => e.Message.Contains("for abstraction rules only"), text);
            }
        }

        [Fact]
        public void ExitForInsideAStringIsOnlyText()
        {
            var result =
                RuleLanguageRunner.Parse("Matched = Payload.Country = \"Exit For\"", RuleParse.AbstractionRule);

            result.Message.Should().Be("Compiled");
            result.UsesCursor.Should().BeFalse();
        }

        [Fact]
        public void ExitForBuiltFromAStringIsNeverControl()
        {
            var result = RuleLanguageRunner.Parse("Matched = True\n\"Exit For\"", RuleParse.AbstractionRule);

            result.Compiled.Should().BeFalse();
        }
    }
}