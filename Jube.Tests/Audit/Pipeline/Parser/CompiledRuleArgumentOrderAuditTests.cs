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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query.Models;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ReflectionHelpers;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Simulation;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.GraphRecallProtocol;
using Jube.HttpAdaptationProtocol;
using Jube.Parser;
using Jube.Test.Infrastructure;
using Jube.Test.RuleParser;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Parser
{
    [Trait("Category", "Unit")]
    public sealed class CompiledRuleArgumentOrderAuditTests
    {
        private const string RuleText =
            "If TTLCounter.V = 1 And Abstraction.A = 2 And AbstractionCalculation.C = 3 And Dictionary.D = 4 And " +
            "Sanction.S = 5 And ExhaustiveAdaptation.E = 6 And AdvancedAnalyticsAdaptation.AA = 7 And " +
            "HTTPAdaptation.H = 8 And List.L.Contains(\"x\") And Activation.R And Payload.Amount = 9 Then\n" +
            "   Return True\nEnd If";

        private static Task<EntityAnalysisModelActivationRule.Match> LoadAsync()
        {
            var environment = RuleParseTests.Environment();
            environment.RequestXPaths["Amount"] = new RuleParseEnvironmentRequestXPathDto
                { DataTypeId = 3, Cache = true };
            environment.TtlCounters = ["V"];
            environment.AbstractionRules = ["A"];
            environment.AbstractionCalculations = ["C"];
            environment.Dictionaries = ["D"];
            environment.Sanctions = ["S"];
            environment.ExhaustiveAdaptations = ["E"];
            environment.AdvancedAnalyticsAdaptations = ["AA"];
            environment.HttpAdaptations = ["H"];
            environment.Lists = ["L"];
            environment.ActivationRules = ["R"];
            environment.ThresholdBreaches = [];
            environment.Graph = [];
            environment.Svirfd = [];

            var parsed = RuleParse.Execute(RuleText, RuleParse.ActivationRule, environment, TestLog.NoOp,
                RuleParse.EngineReferences(RuleParse.ActivationRule), engineWrap: true);

            parsed.Compiled.Should().BeTrue(parsed.Message);

            return RuleRunner.Sandbox.GetDelegateAsync<EntityAnalysisModelActivationRule.Match>(parsed);
        }

        private static async Task<bool> RunAsync(string? change)
        {
            var payload = new EntityAnalysisModelInstanceEntryPayload
            {
                Payload = new DictionaryNoBoxing<string>(),
                TtlCounter = new PooledDictionary<string, double> { ["V"] = change == "ttl" ? 99 : 1 },
                Abstraction = new PooledDictionary<string, double> { ["A"] = change == "abstraction" ? 99 : 2 },
                AbstractionCalculation = new PooledDictionary<string, double>
                    { ["C"] = change == "calculation" ? 99 : 3 },
                Dictionary = new PooledDictionary<string, double> { ["D"] = change == "dictionary" ? 99 : 4 },
                Sanction = new PooledDictionary<string, double> { ["S"] = change == "sanction" ? 99 : 5 },
                ExhaustiveAdaptation = new PooledDictionary<string, double> { ["E"] = change == "exhaustive" ? 99 : 6 },
                AdvancedAnalyticsAdaptation = new PooledDictionary<string, double>
                {
                    ["AA"] = change == "advanced" ? 99 : 7
                },
                HttpAdaptation = new PooledDictionary<string, Adaptation>
                {
                    ["H"] = new() { Value = change == "http" ? 99 : 8 }
                },
                Activation = new PooledDictionary<string, EntityModelActivationRulePayload>(),
                Graph = new PooledDictionary<string, GraphEntity>()
            };

            payload.Payload.Add("Amount", change == "payload" ? 99d : 9d);

            if (change != "activation")
            {
                payload.Activation["R"] = new EntityModelActivationRulePayload();
            }

            var snapshot = new ModelSnapshot
            {
                EntityAnalysisModelLists = new Dictionary<string, List<string>>
                {
                    ["L"] = change == "list" ? ["y"] : ["x"]
                }
            };

            var rule = new EntityAnalysisModelActivationRule { ActivationRuleCompileDelegate = await LoadAsync() };

            return ReflectRuleHelper.Execute(rule, snapshot, payload, payload.Dictionary,
                TestLog.NoOp);
        }

        [Fact]
        public async Task EverySourceReachesTheRuleThroughItsOwnArgumentAsync()
        {
            (await RunAsync(null)).Should().BeTrue();
        }

        [Theory]
        [InlineData("ttl")]
        [InlineData("abstraction")]
        [InlineData("calculation")]
        [InlineData("dictionary")]
        [InlineData("sanction")]
        [InlineData("exhaustive")]
        [InlineData("advanced")]
        [InlineData("http")]
        [InlineData("list")]
        [InlineData("activation")]
        [InlineData("payload")]
        public async Task ChangingAnyOneSourceMakesTheRuleFalseAsync(string change)
        {
            (await RunAsync(change)).Should().BeFalse();
        }
    }
}