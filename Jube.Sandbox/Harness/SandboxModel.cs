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
using System.Diagnostics;
using System.Linq;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Sandbox.Harness.Models;
using log4net;

namespace Jube.Sandbox.Harness
{
    public static class SandboxModel
    {
        public static Context CreateContext(IEnumerable<CompiledExample> examples, ILog log)
        {
            var entityAnalysisModel = new EntityAnalysisModel
            {
                Instance =
                {
                    Name = "Sandbox",
                    Guid = Guid.NewGuid()
                }
            };

            entityAnalysisModel.Snapshot.EntityAnalysisModelInlineScripts.AddRange(examples.Select(e => e.Script));

            entityAnalysisModel.Snapshot.EntityAnalysisModelInlineFunctions.Add(new EntityAnalysisModelInlineFunction
            {
                Id = 1,
                Name = "AmountUsd",
                ReturnDataTypeId = 3,
                FunctionCalculationCompileDelegate = (_, _, _, _, _) => null
            });

            entityAnalysisModel.Snapshot.ModelGatewayRules.Add(new EntityModelGatewayRule
            {
                EntityAnalysisModelGatewayRuleId = 1,
                Name = "AllTransactions",
                GatewaySample = 1.1,
                MaxResponseElevation = 10,
                GatewayRuleCompileDelegate = (_, _, _, _, _) => true
            });

            entityAnalysisModel.Snapshot.EntityAnalysisModelAbstractionCalculations.Add(
                new EntityAnalysisModelAbstractionCalculation
                {
                    Id = 1,
                    Name = "DeclineRatio",
                    FunctionCalculationCompileDelegate = (_, _, _, _, _, _, _, _, _) => double.NaN
                });

            var payload = new DictionaryNoBoxing<string>();

            payload.Add("AccountId", "GRP7-000123");
            payload.Add("AccountType", "Personal");
            payload.Add("Currency", "usd");
            payload.Add("CurrencyAmount", 4.5);
            payload.Add("Channel", "Internal");
            payload.Add("Trusted", true);
            payload.Add("IP", "10.1.2.3");
            payload.Add("BusinessName", "Robert Mugabe Trading Limited");
            payload.Add("PrecomputedScore", 0.42);
            payload.Add("RelationshipManagerEmail", "manager@example.com");
            payload.Add("Region", "EMEA");

            return new Context
            {
                EntityAnalysisModel = entityAnalysisModel,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = payload,
                    Dictionary = new PooledDictionary<string, double>(),
                    AbstractionCalculation = new PooledDictionary<string, double>(),
                    Abstraction = new PooledDictionary<string, double>(),
                    TtlCounter = new PooledDictionary<string, double>(),
                    Sanction = new PooledDictionary<string, double>(),
                    Activation = new PooledDictionary<string, EntityModelActivationRulePayload>(),
                    ArchiveKeys = [],
                    InvokeTaskPerformance = new InvokeTaskPerformance(),
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid()
                },
                Random = new Random(1),
                Log = log,
                Stopwatch = Stopwatch.StartNew(),
                LogSampled = true
            };
        }
    }
}