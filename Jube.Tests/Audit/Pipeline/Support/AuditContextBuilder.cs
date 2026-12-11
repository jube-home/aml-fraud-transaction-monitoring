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
using System.Diagnostics;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.HttpAdaptationProtocol;
using Jube.Test.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Test.Infrastructure;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Pipeline.Support
{
    public static class AuditContextBuilder
    {
        public static Context Create(double randomDraw = 0.1, int? reprocessingRuleInstanceId = null)
        {
            return new Context
            {
                EntityAnalysisModel = new EntityAnalysisModel(),
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = new DictionaryNoBoxing<string>(),
                    Activation = new PooledDictionary<string, EntityModelActivationRulePayload>(),
                    TtlCounter = new PooledDictionary<string, double>(),
                    Dictionary = new PooledDictionary<string, double>(),
                    Abstraction = new PooledDictionary<string, double>(),
                    AbstractionCalculation = new PooledDictionary<string, double>(),
                    Sanction = new PooledDictionary<string, double>(),
                    HttpAdaptation = new PooledDictionary<string, Adaptation>(),
                    ExhaustiveAdaptation = new PooledDictionary<string, double>(),
                    ArchiveKeys = [],
                    InvokeTaskPerformance = new InvokeTaskPerformance(),
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                    EntityAnalysisModelReprocessingRuleInstanceId = reprocessingRuleInstanceId
                },
                Random = new FixedRandom(randomDraw),
                Environment = TestDynamicEnvironment.Create(),
                Stopwatch = Stopwatch.StartNew(),
                Log = TestLog.NoOp,
                LogSampled = true
            };
        }

        public static EntityAnalysisModelActivationRule Rule(string name, bool matched, bool visible = true)
        {
            return new EntityAnalysisModelActivationRule
            {
                Id = Math.Abs(name.GetHashCode()) % 100000,
                Guid = Guid.NewGuid(),
                Name = name,
                Visible = visible,
                ActivationSample = 1,
                EnableReprocessing = true,
                ActivationRuleCompileDelegate = (_, _, _, _, _, _, _, _, _, _, _, _, _, _, _) => matched
            };
        }
    }
}
