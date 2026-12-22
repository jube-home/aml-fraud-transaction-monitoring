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

using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.Migrations;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class MasterRouteContractConventionTests
    {
        private static readonly string[] groups =
        [
            "EntityAnalysisModelRequestXPath", "CaseWorkflowAction", "CaseWorkflowDisplay", "CaseWorkflowFilter",
            "CaseWorkflowForm", "CaseWorkflowMacro", "CaseWorkflowPriority", "CaseWorkflowStatus", "CaseWorkflowXPath",
            "SessionCaseJournal"
        ];

        private static string Source(string group)
        {
            var root = Path.Combine(SqlScriptSteps.SolutionDirectory(), "Jube.App", "Endpoints");

            var path = Directory.EnumerateFiles(root, group + "Endpoints.cs", SearchOption.AllDirectories).Single();

            return File.ReadAllText(path);
        }

        private static string[] Routes(string group)
        {
            return
            [
                .. Regex.Matches(Source(group), """
                                                \.Map(?:Get|Post|Put|Delete|Patch)\(\s*"(?<route>[^"]*)"
                                                """)
                    .Select(m => m.Groups["route"].Value)
            ];
        }

        [Theory]
        [InlineData("EntityAnalysisModelRequestXPath", "ByCasesWorkflowId/{casesWorkflowId:int}")]
        [InlineData("CaseWorkflowAction", "ByCasesWorkflowId/{casesWorkflowId:int}")]
        [InlineData("CaseWorkflowAction", "ByCasesWorkflowIdActiveOnly/{id:int}")]
        [InlineData("CaseWorkflowAction", "ByCasesWorkflowGuidActiveOnly/{guid:guid}")]
        [InlineData("CaseWorkflowDisplay", "ByCasesWorkflowId/{casesWorkflowId:int}")]
        [InlineData("CaseWorkflowDisplay", "ByCasesWorkflowIdActiveOnly/{id:int}")]
        [InlineData("CaseWorkflowDisplay", "ByCasesWorkflowGuidActiveOnly/{guid:guid}")]
        [InlineData("CaseWorkflowFilter", "ByCasesWorkflowId/{casesWorkflowId:int}")]
        [InlineData("CaseWorkflowFilter", "ByCasesWorkflowIdActiveOnly")]
        [InlineData("CaseWorkflowFilter", "ByCasesWorkflowGuidActiveOnly")]
        [InlineData("CaseWorkflowForm", "ByCasesWorkflowId/{casesWorkflowId:int}")]
        [InlineData("CaseWorkflowForm", "ByCasesWorkflowIdActiveOnly/{id:int}")]
        [InlineData("CaseWorkflowForm", "ByCasesWorkflowGuidActiveOnly/{guid:guid}")]
        [InlineData("CaseWorkflowMacro", "ByCasesWorkflowId/{casesWorkflowId:int}")]
        [InlineData("CaseWorkflowMacro", "ByCasesWorkflowIdActiveOnly/{id:int}")]
        [InlineData("CaseWorkflowMacro", "ByCasesWorkflowGuidActiveOnly/{guid:guid}")]
        [InlineData("CaseWorkflowPriority", "ByCasesWorkflowIdActiveOnly/{id:int}")]
        [InlineData("CaseWorkflowPriority", "ByCasesWorkflowGuidActiveOnly/{guid:guid}")]
        [InlineData("CaseWorkflowStatus", "ByCasesWorkflowIdActiveOnly/{id:int}")]
        [InlineData("CaseWorkflowStatus", "ByCasesWorkflowGuidActiveOnly/{guid:guid}")]
        [InlineData("CaseWorkflowXPath", "ByCasesWorkflowId/{casesWorkflowId:int}")]
        [InlineData("CaseWorkflowXPath", "ByCasesWorkflowIdActiveOnlyDrill/{id:int}")]
        [InlineData("CaseWorkflowXPath", "ByCasesWorkflowGuidActiveOnlyDrill/{guid:guid}")]
        [InlineData("SessionCaseJournal", "ByCasesWorkflowGuid/{guid:guid}")]
        public void ARouteThatMasterShipsIsStillMappedUnderItsOriginalSpelling(string group, string route)
        {
            Routes(group).Should().Contain(route);
        }

        [Theory]
        [InlineData("RespCallCounterEndpoints.cs", "/api/RedisCallCounter")]
        [InlineData("RespConnectionEventEndpoints.cs", "/api/RedisConnectionEvent")]
        [InlineData("RespConnectionMultiplexerMetricEndpoints.cs", "/api/RedisConnectionMultiplexerMetric")]
        [InlineData("RespMetricEndpoints.cs", "/api/RedisMetric")]
        [InlineData("RespSentinelEventEndpoints.cs", "/api/RedisSentinelEvent")]
        [InlineData("RespSentinelStatusEndpoints.cs", "/api/RedisSentinelStatus")]
        [InlineData("RespSlowOperationEndpoints.cs", "/api/RedisSlowOperation")]
        [InlineData("AskJoobyAnalyticsInstanceEndpoints.cs", "/api/AdvancedAnalyticsInstance")]
        [InlineData("AskJoobyAnalyticsModelEndpoints.cs", "/api/AdvancedAnalyticsModel")]
        [InlineData("UserRegistryEndpoints.cs", "ByEntityAnalysisModelGuid/{roleRegistryGuid:guid}")]
        [InlineData("VisualisationRegistryDatasourceCommandExecutionEndpoints.cs",
            "/api/GetByVisualisationRegistryDatasourceCommandExecutionQuery")]
        public void ARouteSpellingMasterShippedIsStillServedAlongsideItsReplacement(string file, string route)
        {
            var root = Path.Combine(SqlScriptSteps.SolutionDirectory(), "Jube.App", "Endpoints");
            var path = Directory.EnumerateFiles(root, file, SearchOption.AllDirectories).Single();

            File.ReadAllText(path).Should().Contain("\"" + route + "\"");
        }

        [Fact]
        public void NoRouteOfTheRestoredGroupsUsesTheMisspeltFormThatMasterNeverShipped()
        {
            var offenders = groups.SelectMany(group => Routes(group)
                .Where(route => Regex.IsMatch(route, @"^ByCaseWorkflow(Guid|Id)(ActiveOnly(Drill)?)?(/|$)")
                                && !(group == "CaseWorkflowStatus" && route.StartsWith("ByCaseWorkflow")
                                                                   && !route.Contains("ActiveOnly")))
                .Select(route => group + "/" + route)).ToList();

            offenders.Should().BeEmpty("master's routes are contracts for API-key clients and keep their spelling");
        }
    }
}