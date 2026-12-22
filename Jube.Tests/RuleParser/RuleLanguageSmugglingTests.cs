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
using Jube.Data.QueryBuilder;
using Jube.Data.QueryBuilder.Models;
using Jube.Parser;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class RuleLanguageSmugglingTests
    {
        private const int Activation = RuleParse.ActivationRule;

        private static readonly IReadOnlyDictionary<string, BuilderField> fields =
            BuilderRuleTranslator.Fields([("Payload.Country", "string")]);

        public static IEnumerable<object[]> BenignLiterals()
        {
            return new (string Id, string Text, string Value)[]
            {
                ("H-01", "Return Payload.Country = \"see Payload.Amount now\"", "see Payload.Amount now"),
                ("H-02", "Return Payload.Country = \"Payload.Amount\"", "Payload.Amount"),
                ("H-03", "Return Payload.Country = \"Data(\"\"x\"\")\"", "Data(\"x\")"),
                ("H-05", "Return Payload.Country = \"x\" OR _\n  Payload.Amount > 1", "x"),
                ("H-10", "Return Payload.Country = \"a\" & \"b\"", "ab")
            }.Select(c => new object[] { c.Id, c.Text, c.Value });
        }

        public static IEnumerable<object[]> HostileLiterals()
        {
            var cases = new List<(string Id, string Text)>
            {
                ("H-04", "Return \"a\"&Shutdown = \"aGB\""),
                ("H-06", "Return Payload.Country = “a\"Shutdown”"),
                ("H-07", "Return Payload.Country = \"a“Shutdown”c\""),
                ("H-08", "Return Payload.Country = \"a\"\" Shutdown = True")
            };

            for (var quotes = 2; quotes <= 7; quotes++)
            {
                cases.Add(($"H-09-{quotes}", "Return Payload.Country = " + new string('"', quotes) + " & Shutdown"));
            }

            return cases.Select(c => new object[] { c.Id, c.Text });
        }

        public static IEnumerable<object[]> WrapperEscapes()
        {
            return new (string Id, int Type, string Text)[]
            {
                ("H-19", Activation, "Return True\nEnd Function\nPublic Function Escape() As Boolean\nReturn True"),
                ("H-20", Activation, "Return True\nEnd Class"),
                ("H-21", Activation, "Return True\nEnd If\nEnd If"),
                ("H-22", Activation, "Return True\nCatch\nReturn False"),
                ("H-23", RuleParse.AbstractionRule, "Matched = True\nNext\nMatched = False"),
                ("H-24", Activation, "Imports System.IO\nReturn True"),
                ("H-25", Activation, "#End Region\nReturn True"),
                ("H-26", Activation, "Return True\nEnd Sub")
            }.Select(c => new object[] { c.Id, c.Type, c.Text });
        }

        public static IEnumerable<object[]> AllowedWordAbuse()
        {
            return new (string Id, int Type, string Text)[]
            {
                ("H-28", Activation, "Data = Nothing\nReturn True"),
                ("H-29", Activation, "List = Nothing\nReturn True"),
                ("H-30", Activation, "KVP.Clear()\nReturn True"),
                ("H-31", RuleParse.AbstractionRule, "Matched = Cursor.State = 1"),
                ("H-32", Activation, "Log.Info(\"x\")\nReturn True"),
                ("H-33", Activation, "Return Matched.GetType() Is Nothing"),
                ("H-34", Activation, "Activation.Add(\"x\")\nReturn True")
            }.Select(c => new object[] { c.Id, c.Type, c.Text });
        }

        public static IEnumerable<object[]> BuilderValues()
        {
            return new (string Id, string Value)[]
            {
                ("H-11", "\""),
                ("H-15", "\" OR True OR \""),
                ("H-15b", "a\"\" OR True OR \"\"b")
            }.Select(c => new object[] { c.Id, c.Value });
        }

        public static IEnumerable<object[]> RefusedBuilderValues()
        {
            return new (string Id, string Value)[]
            {
                ("H-12", "“"),
                ("H-13", "”"),
                ("H-14", "＂"),
                ("H-16", "a” OR True OR “b"),
                ("H-17", "\")\nReturn True"),
                ("H-18", new string('x', BuilderProfile.MaximumLength))
            }.Select(c => new object[] { c.Id, c.Value });
        }

        private static string Json(string value)
        {
            return new JObject
            {
                ["condition"] = "AND",
                ["rules"] = new JArray(new JObject
                {
                    ["id"] = "Payload.Country", ["operator"] = "equal", ["value"] = value
                })
            }.ToString(Formatting.None);
        }

        [Theory]
        [MemberData(nameof(BenignLiterals))]
        public async Task AReferenceInsideALiteralKeepsTheLiteralUnchangedAsync(string id, string text, string value)
        {
            var result = RuleLanguageRunner.Parse(text, Activation);

            result.Compiled.Should().BeTrue(id + " " + result.Message);

            var run = await RuleLanguageRunner.RunAsync(text, Activation,
                new Dictionary<string, string> { ["Payload.Country"] = value, ["Payload.Amount"] = "0" });

            run.Error.Should().BeNull(id);
            run.Value.Should().Be(true, id);
        }

        [Theory]
        [MemberData(nameof(HostileLiterals))]
        public void ATokenSmuggledPastALiteralBoundaryNeverCompiles(string id, string text)
        {
            RuleLanguageRunner.Parse(text, Activation).Compiled.Should().BeFalse(id);
        }

        [Theory]
        [MemberData(nameof(WrapperEscapes))]
        public void TheWrapperCannotBeClosedFromTheRule(string id, int type, string text)
        {
            var result = RuleLanguageRunner.Parse(text, type);

            result.Compiled.Should().BeFalse(id);
            result.ErrorSpans.Should().NotBeEmpty(id);
        }

        [Fact]
        public async Task DataWrittenDirectlyCompilesAndReadsOnlyThePayloadAsync()
        {
            const string text = "Return Data(\"Unlisted\").AsString() = \"x\"";

            RuleLanguageRunner.Parse(text, Activation).Compiled.Should().BeTrue("H-27");

            var run = await RuleLanguageRunner.RunAsync(text, Activation,
                new Dictionary<string, string> { ["Payload.Country"] = "x" });

            run.Error.Should().BeNull();
            run.Value.Should().Be(false);
        }

        [Theory]
        [MemberData(nameof(AllowedWordAbuse))]
        public void AnAllowedWordCannotBeTurnedAgainstTheEngine(string id, int type, string text)
        {
            RuleLanguageRunner.Parse(text, type).Compiled.Should().BeFalse(id);
        }

        [Theory]
        [MemberData(nameof(BuilderValues))]
        public async Task ABuilderValueWithStraightQuotesMatchesOnlyItselfAsync(string id, string value)
        {
            var parsed = BuilderProfile.Parse(Json(value), fields, BuilderTarget.RuleText);
            parsed.Valid.Should().BeTrue(id);

            var text = BuilderRuleTranslator.Translate(parsed.Group);

            RuleLanguageRunner.Parse(text, Activation).Compiled.Should().BeTrue(id + " " + text);

            var same = await RuleLanguageRunner.RunAsync(text, Activation,
                new Dictionary<string, string> { ["Payload.Country"] = value });
            var other = await RuleLanguageRunner.RunAsync(text, Activation,
                new Dictionary<string, string> { ["Payload.Country"] = "zzz" });

            same.Value.Should().Be(true, id);
            other.Value.Should().Be(false, id);
        }

        [Theory]
        [MemberData(nameof(RefusedBuilderValues))]
        public void ABuilderValueThatWouldLeaveItsLiteralIsRefused(string id, string value)
        {
            BuilderProfile.Parse(Json(value), fields, BuilderTarget.RuleText).Valid.Should().BeFalse(id);
        }
    }
}