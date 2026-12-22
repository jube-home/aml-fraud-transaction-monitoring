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
using FluentAssertions;
using Jube.Data.Query.Models;
using Jube.Migrations.Upgrade;
using Jube.Migrations.Upgrade.Models;
using Jube.Parser;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Migrations.Upgrade
{
    [Trait("Category", "Unit")]
    public sealed class UpgradeRuleScriptCompilerTests
    {
        private const string LargeAmount = "If Payload.Amount > 100 Then\n  Return True\nEnd If";

        private static Dictionary<int, RuleParseEnvironmentDto> Environments()
        {
            return new Dictionary<int, RuleParseEnvironmentDto>
            {
                [2] = new()
                {
                    RequestXPaths = new Dictionary<string, RuleParseEnvironmentRequestXPathDto>
                    {
                        ["Amount"] = new() { DataTypeId = 3, DefaultValue = "0" }
                    },
                    TtlCounters = [],
                    AbstractionRules = [],
                    Sanctions = [],
                    AbstractionCalculations = [],
                    HttpAdaptations = [],
                    ExhaustiveAdaptations = [],
                    AdvancedAnalyticsAdaptations = [],
                    ThresholdBreaches = [],
                    Graph = [],
                    Svirfd = [],
                    ActivationRules = []
                }
            };
        }

        private static UpgradeRuleScript Script(string name, string text, int parseType = RuleParse.ActivationRule)
        {
            return new UpgradeRuleScript(2, "EntityAnalysisModelActivationRule", name, parseType, false, text);
        }

        [Fact]
        public void AScriptThatCompilesWithTheVersionTwoWrapperIsNotListed()
        {
            UpgradeRuleScriptCompiler.Failures([Script("LargeAmount", LargeAmount)], Environments(), TestLog.NoOp)
                .Should().BeEmpty();
        }

        [Fact]
        public void AnEmptyScriptIsNotCompiled()
        {
            UpgradeRuleScriptCompiler.Failures([Script("Empty", "  ")], Environments(), TestLog.NoOp)
                .Should().BeEmpty();
        }

        [Theory]
        [InlineData("Graph")]
        [InlineData("Svirfd")]
        [InlineData("ThresholdBreach")]
        public void AScriptDeclaringANameTheVersionTwoWrapperTakesIsListedWithItsRuleAndModel(string name)
        {
            var text = $"Dim {name} As Double = 100\nIf Payload.Amount > {name} Then\n  Return True\nEnd If";

            UpgradeRuleScriptCompiler.Failures([Script("Collides", text), Script("LargeAmount", LargeAmount)],
                    Environments(), TestLog.NoOp)
                .Should().ContainSingle().Which.Should()
                .StartWith("EntityAnalysisModelActivationRule \"Collides\" of model 2: ");
        }

        [Fact]
        public void AScriptOfAModelWithNoEnvironmentIsCompiledAgainstAnEmptyOne()
        {
            UpgradeRuleScriptCompiler.Failures(
                [
                    new UpgradeRuleScript(9, "EntityAnalysisModelGatewayRule", "Plain", RuleParse.GatewayRule, false,
                        "Return True")
                ], Environments(), TestLog.NoOp)
                .Should().BeEmpty();
        }
    }
}