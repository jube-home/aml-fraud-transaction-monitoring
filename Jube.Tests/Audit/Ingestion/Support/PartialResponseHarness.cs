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
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Test.Infrastructure;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using EngineContext = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Ingestion.Support
{
    public static class PartialResponseHarness
    {
        public static readonly DateTime CreatedDate = new(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc);

        public static readonly DateTime ReferenceDate = new(2024, 6, 15, 11, 0, 0, DateTimeKind.Utc);

        public static (JObject Json, byte[] Bytes) Build(Action<ModelSnapshotBuilder>? snapshot = null,
            Action<EntityAnalysisModelInstanceEntryPayload>? payload = null,
            Action<EntityAnalysisModel>? model = null)
        {
            var entityAnalysisModel = new EntityAnalysisModel
            {
                Instance = { TenantRegistryId = 7, Guid = Guid.NewGuid() }
            };

            var builder = new ModelSnapshotBuilder(entityAnalysisModel.Snapshot);
            snapshot?.Invoke(builder);
            var built = builder.Build();
            entityAnalysisModel.PublishSnapshot(built);
            model?.Invoke(entityAnalysisModel);

            var entry = new EntityAnalysisModelInstanceEntryPayload
            {
                Payload = new DictionaryNoBoxing<string>(),
                Activation = new PooledDictionary<string, EntityModelActivationRulePayload>(),
                Dictionary = new PooledDictionary<string, double>(),
                TtlCounter = new PooledDictionary<string, double>(),
                Sanction = new PooledDictionary<string, double>(),
                Abstraction = new PooledDictionary<string, double>(),
                AbstractionCalculation = new PooledDictionary<string, double>(),
                HttpAdaptation = new PooledDictionary<string, Jube.HttpAdaptationProtocol.Adaptation>(),
                ExhaustiveAdaptation = new PooledDictionary<string, double>(),
                AdvancedAnalyticsAdaptation = new PooledDictionary<string, double>(),
                Graph = new PooledDictionary<string, GraphRecallProtocol.GraphEntity>(),
                Svirfd = new PooledDictionary<string, global::Svirfd.IpResponse>(),
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                EntityInstanceEntryId = "T-1",
                CreatedDate = CreatedDate,
                ReferenceDate = ReferenceDate,
                ResponseElevation = new ResponseElevation { Value = 4 },
                InvokeTaskPerformance = new InvokeTaskPerformance()
            };

            payload?.Invoke(entry);

            var context = new EngineContext
            {
                EntityAnalysisModel = entityAnalysisModel,
                Snapshot = built,
                EntityAnalysisModelInstanceEntryPayload = entry,
                Environment = TestDynamicEnvironment.Create(),
                Stopwatch = Stopwatch.StartNew(),
                Log = TestLog.NoOp
            };

            var bytes = BuildJsonResponses.BuildPartialResponsePayloadJson(context, new JsonSerializer());

            return (ResponseJson.Parse(bytes), bytes);
        }
    }
}
