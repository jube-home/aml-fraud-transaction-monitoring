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
using System.Text.Json;
using FluentAssertions;
using Jube.App.Code.Waf;
using Jube.App.Code.Waf.Models;
using Jube.Service.Process.Library;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Waf
{
    [Trait("Category", "Unit")]
    public sealed class WafProcessDocumentTests
    {
        private static WafInspectionResult Inspect(string route, object body)
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["WafMaxInspectionMilliseconds"] = "10000"
            });

            var json = JsonSerializer.Serialize(body, JsonSerializerOptions.Web);

            return new WafInspector(WafTestRuleSets.SeededRegistry(), environment).Inspect(
                new WafInspectionRequest("Http", route, "POST", "127.0.0.1", "tester", "trace",
                    JsonBodyFlattener.Flatten(json)));
        }

        [Theory]
        [InlineData("/api/ProcessDryRun")]
        [InlineData("/api/ProcessBacktest")]
        [InlineData("/api/ProcessDefinition/Upload")]
        public void EveryLibraryDocumentSentAsJsonTripsNoSeededSignatureWithNoException(string route)
        {
            foreach (var definition in ProcessLibrary.Definitions.Concat(ProcessLibrary.DemonstrationDrafts))
            {
                var result = Inspect(route,
                    new { kind = (int)definition.Kind, name = definition.Name, content = definition.Xml });

                result.Matches.Should().BeEmpty(definition.Key + " " + string.Join(", ",
                    result.Matches.Select(m => m.SignatureName)));
            }
        }

        [Theory]
        [InlineData("/api/ProcessDryRun")]
        [InlineData("/api/ProcessBacktest")]
        [InlineData("/api/ProcessDefinition/Upload")]
        public void ADocumentInTheEarlierExpressionFormIsRefusedByTheTemplateSignature(string route)
        {
            var result = Inspect(route, new
            {
                kind = 1, name = "n",
                content = "<conditionExpression>${priority > 1}</conditionExpression>"
            });

            result.Blocked.Should().BeTrue();
            result.Matches.Where(m => m.Drop).Should()
                .Contain(m => m.SignatureName == "OWASP-SSTI-BRACES" && m.Field == "$.content");
        }

        [Theory]
        [InlineData("/api/ProcessDryRun/Version/12")]
        [InlineData("/api/ProcessBacktest/Version/12")]
        public void ARunOfAStoredVersionCarriesNothingTheFirewallRefuses(string route)
        {
            var result = Inspect(route, new
            {
                variables = new[] { new { key = "priority", value = "3" } },
                choices = new[] { new { key = "review", value = "approve" } },
                results = new[] { new { key = "note", value = "{\"id\": 9}" } },
                failingSteps = new[] { "note" }
            });

            result.Blocked.Should().BeFalse();
        }
    }
}
