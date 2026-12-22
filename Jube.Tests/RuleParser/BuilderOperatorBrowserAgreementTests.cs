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
using System.IO;
using System.Linq;
using System.Text;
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
    public sealed class BuilderOperatorBrowserAgreementTests
    {
        private static string Generate()
        {
            var rows = new JArray();

            foreach (var definition in BuilderOperators.All.Where(o => o.Template != null))
            {
                foreach (var type in definition.RuleTextTypes)
                {
                    var json = BuilderOperatorCatalogueTests.Json(definition, type);
                    var parsed = BuilderProfile.Parse(json, BuilderOperatorCatalogueTests.Fields,
                        BuilderTarget.RuleText);

                    rows.Add(new JObject
                    {
                        ["operator"] = definition.Type,
                        ["type"] = type.ToString().ToLowerInvariant(),
                        ["rules"] = JToken.Parse(json),
                        ["text"] = parsed.Valid ? BuilderRuleTranslator.Translate(parsed.Group) : null
                    });
                }
            }

            return new JObject
            {
                ["fields"] = new JObject(BuilderOperatorCatalogueTests.Fields.Values
                    .OrderBy(f => f.Id, StringComparer.Ordinal)
                    .Select(f => new JProperty(f.Id, f.Type.ToString().ToLowerInvariant()))),
                ["generated"] = rows
            }.ToString(Formatting.Indented).Replace("\r\n", "\n") + "\n";
        }

        [Fact]
        public void EveryOperatorAndTypeRendersTheSameTextInTheBrowser()
        {
            var path = Path.Combine(BuilderOperatorCatalogueSnapshotTests.VueTestsDirectory(),
                "operatorAgreement.generated.json");
            var current = Generate();

            if (Environment.GetEnvironmentVariable(BuilderOperatorCatalogueSnapshotTests.CaptureVariable) == "1")
            {
                File.WriteAllText(path, current, new UTF8Encoding(false));
            }

            JObject.Parse(current)["generated"]!.Should().OnlyContain(r => r["text"]!.Type == JTokenType.String);
            File.ReadAllText(path).Should().Be(current,
                $"{path} is written from the server translator; capture it with {BuilderOperatorCatalogueSnapshotTests.CaptureVariable}=1");
        }
    }
}