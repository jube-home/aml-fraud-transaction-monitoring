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
using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Data.Query.Models;
using Jube.Data.QueryBuilder;
using Jube.Data.QueryBuilder.Models;
using Jube.Parser;
using Jube.Test.Infrastructure;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class BuilderParityFixtureTests
    {
        private static readonly JObject fixture = JObject.Parse(File.ReadAllText(
            Path.Combine(BuilderOperatorCatalogueSnapshotTests.VueTestsDirectory(), "builderParityFixture.json")));

        private static IReadOnlyDictionary<string, BuilderField> Fields()
        {
            return BuilderRuleTranslator.Fields(((JObject)fixture["fields"]!).Properties()
                .Select(p => (p.Name, p.Value.Value<string>())));
        }

        private static RuleParseEnvironmentDto Environment()
        {
            var environment = new RuleParseEnvironmentDto { Tokens = ["Matched"] };

            foreach (var property in ((JObject)fixture["fields"]!).Properties())
            {
                var parts = property.Name.Split('.');

                if (parts[0] == "List")
                {
                    environment.Lists.Add(parts[1]);
                    continue;
                }

                environment.RequestXPaths[parts[1]] = new RuleParseEnvironmentRequestXPathDto
                {
                    DataTypeId = property.Value.Value<string>() switch
                    {
                        "string" => 1, "integer" => 2, "double" => 3, "datetime" => 4, _ => 5
                    },
                    Cache = true
                };
            }

            return environment;
        }

        public static IEnumerable<object[]> Cases()
        {
            return ((JArray)fixture["cases"]!).Select(c => new object[] { c.Value<string>("id")! });
        }

        private static JToken Case(string id)
        {
            return ((JArray)fixture["cases"]!).Single(c => c.Value<string>("id") == id);
        }

        [Fact]
        public void TheFixtureHoldsTheSharedRows()
        {
            Cases().Count().Should().BeGreaterThanOrEqualTo(96);
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void TheServerTranslatesEachRowExactlyAsTheBrowserDoes(string id)
        {
            var row = Case(id);
            var parsed =
                BuilderProfile.Parse(row["rules"]!.ToString(Formatting.None), Fields(), BuilderTarget.RuleText);

            if (!row.Value<bool>("valid"))
            {
                parsed.Valid.Should().BeFalse(id);

                return;
            }

            parsed.Errors.Should().BeEmpty(id);

            var text = BuilderRuleTranslator.Translate(parsed.Group);
            text.Should().Be(row.Value<string>("text"), id);

            var compiled = RuleParse.Execute(text, RuleParse.GatewayRule, Environment(), TestLog.NoOp,
                RuleParse.DefaultReferences());

            compiled.Message.Should().Be("Compiled", id);
        }

        [Theory]
        [InlineData(200, true)]
        [InlineData(201, false)]
        public void TwoHundredRulesAreAcceptedAndTwoHundredAndOneRefused(int count, bool valid)
        {
            var group = new JObject
            {
                ["condition"] = "AND",
                ["rules"] = new JArray(Enumerable.Range(0, count).Select(_ => new JObject
                {
                    ["id"] = "Payload.Amount", ["operator"] = "greater", ["value"] = "1"
                }))
            };

            BuilderProfile.Parse(group.ToString(Formatting.None), Fields(), BuilderTarget.RuleText).Valid.Should()
                .Be(valid);
        }
    }
}