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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.QueryBuilder;
using Jube.Data.QueryBuilder.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Simulation;
using Jube.Parser;
using Jube.Test.Infrastructure;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class BuilderOperatorEdgePayloadTests
    {
        private static readonly Dictionary<BuilderFieldType, string> subjects = new()
        {
            [BuilderFieldType.String] = "Payload.Country",
            [BuilderFieldType.Integer] = "Payload.Count",
            [BuilderFieldType.Double] = "Payload.Amount",
            [BuilderFieldType.DateTime] = "Payload.Opened",
            [BuilderFieldType.Boolean] = "Payload.Flag"
        };

        private static readonly Dictionary<BuilderFieldType, string[]> payloads = new()
        {
            [BuilderFieldType.String] =
                ["", " ", new string('a', 10000), "مرحبا", "💳", "GB"],
            [BuilderFieldType.Integer] = ["0", "-1", "2147483647", "-2147483648"],
            [BuilderFieldType.Double] = ["0", "-0", "4.94065645841247E-324", "1E+308", "NaN", "-1"],
            [BuilderFieldType.DateTime] =
            [
                "0001-01-01T00:00:00Z", "9999-12-31T23:59:59Z", "2028-02-29T12:00:00Z", "2026-03-29T01:00:00Z"
            ],
            [BuilderFieldType.Boolean] = ["True", "False"]
        };

        private static readonly Dictionary<string, List<string>> lists = new()
        {
            ["HighRiskTerms"] = ["GB", "FR"]
        };

        public static IEnumerable<object[]> InMemoryCases()
        {
            return BuilderOperators.All
                .Where(o => o.InMemoryCapable && o.Template != null)
                .SelectMany(o => o.RuleTextTypes.Where(t => o.Evaluators.ContainsKey(t))
                    .Select(t => new object[] { o.Type, t }));
        }

        private static async Task<List<string>> DisagreementsAsync(string json, BuilderFieldType fieldType,
            IEnumerable<string> values)
        {
            var parsed = BuilderProfile.Parse(json, BuilderOperatorCatalogueTests.Fields, BuilderTarget.RuleText);
            parsed.Errors.Should().BeEmpty(json);

            var text = BuilderRuleTranslator.Translate(parsed.Group);
            var compiled = RuleParse.Execute(text, RuleParse.GatewayRule, RuleLanguageEnvironment.Create(),
                TestLog.NoOp, RuleParse.EngineReferences(RuleParse.GatewayRule), engineWrap: true);

            compiled.Compiled.Should().BeTrue(text + " " + compiled.Message);

            var filter = BuilderProfile.Parse(json, BuilderOperatorCatalogueTests.Fields);
            var evaluate = BuilderFilter.CompileValues(filter.Group);
            var subject = subjects[fieldType];
            var dataType = fieldType.ToString().ToLowerInvariant();
            var disagreements = new List<string>();

            foreach (var payload in values)
            {
                var context = InvocationContextBuilder.Blank(1,
                    [new InvocationContextField(subject, "Payload", dataType)], [], false, DateTime.UtcNow);

                InvocationContextBuilder.Overlay(context, new Dictionary<string, string> { [subject] = payload })
                    .Should().BeEmpty(payload);

                InvocationContextBuilder.TryConvertText(dataType, payload, out var typed);

                var engine = await RuleRunner.RunAsync(compiled, RuleParse.GatewayRule, false,
                    RuleRunner.ToInputs(context, lists));

                bool library;

                try
                {
                    library = evaluate(new Dictionary<string, object> { [subject] = typed });
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    disagreements.Add($"{text} with '{payload}': the library threw {ex.GetType().Name}");
                    continue;
                }

                if (engine.Error != null)
                {
                    disagreements.Add($"{text} with '{payload}': the engine threw {engine.Error.GetType().Name}");
                }
                else if (engine.Value is true != library)
                {
                    disagreements.Add($"{text} with '{payload}': engine {engine.Value}, library {library}");
                }
            }

            return disagreements;
        }

        [Theory]
        [MemberData(nameof(InMemoryCases))]
        public async Task EveryInMemoryOperatorAgreesWithTheEngineOnEdgeValuesAsync(string type,
            BuilderFieldType fieldType)
        {
            var json = BuilderOperatorCatalogueTests.Json(BuilderOperators.ByType[type], fieldType);

            var disagreements = await DisagreementsAsync(json, fieldType, payloads[fieldType]);

            disagreements.Should().BeEmpty();
        }

        public static IEnumerable<object[]> ShapedCases()
        {
            return new (string Id, BuilderFieldType Type, string Operator, JToken Value, string[] Values)[]
            {
                ("C-14", BuilderFieldType.Double, "between", new JArray("10", "1"), ["0", "5", "11"]),
                ("C-15", BuilderFieldType.String, "in", new JValue("GB"), ["GB", "gb", "FR"]),
                ("C-16", BuilderFieldType.Integer, "in",
                    new JValue(string.Join(",", Enumerable.Range(0, 200))), ["0", "199", "200"]),
                ("C-17", BuilderFieldType.Double, "not_between", new JArray("5", "5"), ["4", "5", "6"]),
                ("C-18", BuilderFieldType.DateTime, "between",
                    new JArray("2026-01-01T23:00:00Z", "2026-01-02T01:00:00Z"),
                    ["2026-01-01T22:59:59Z", "2026-01-02T00:00:00Z", "2026-01-02T01:00:01Z"]),
                ("C-19", BuilderFieldType.String, "contains", new JValue("x"), ["", "x", "axb"])
            }.Select(c => new object[] { c.Id, c.Type, c.Operator, c.Value.ToString(Formatting.None), c.Values });
        }

        [Theory]
        [MemberData(nameof(ShapedCases))]
        public async Task ShapedValuesAgreeBetweenTheEngineAndTheLibraryAsync(string id, BuilderFieldType fieldType,
            string op, string value, string[] values)
        {
            var json = new JObject
            {
                ["condition"] = "AND",
                ["rules"] = new JArray(new JObject
                {
                    ["id"] = subjects[fieldType], ["operator"] = op, ["value"] = JToken.Parse(value)
                })
            }.ToString(Formatting.None);

            (await DisagreementsAsync(json, fieldType, values)).Should().BeEmpty(id);
        }
    }
}