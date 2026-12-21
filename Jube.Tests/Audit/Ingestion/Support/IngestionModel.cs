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
using System.IO;
using System.Text;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.Helpers;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Ingestion.Support
{
    public static class IngestionModel
    {
        public const string Body = """{"TxnId":"T-1","TxnDateTime":"2024-06-15T12:00:00Z"}""";

        public static EntityAnalysisModel Create(Dictionary<string, string>? settings = null, TestLog? log = null,
            EntityModelGatewayRule? gateway = null, bool queues = true)
        {
            var merged = new Dictionary<string, string>
            {
                ["InvokeIdempotency"] = "False",
                ["MaximumModelInvokeAsyncQueue"] = "10",
                ["ActivationWatcherAllowPersist"] = "True"
            };

            if (settings != null)
            {
                foreach (var (key, value) in settings)
                {
                    merged[key] = value;
                }
            }

            var model = new EntityAnalysisModel
            {
                JsonSerializationHelper = new JsonSerializationHelper(),
                Instance = { Name = "Ingestion", Id = 1, TenantRegistryId = 1, Guid = Guid.NewGuid() },
                Services =
                {
                    CacheService = TestCacheService.Create(out _),
                    Log = log ?? TestLog.NoOp,
                    JubeEnvironment = TestDynamicEnvironment.Create(merged)
                },
                References =
                {
                    EntryXPath = "$.TxnId",
                    EntryName = "TxnId",
                    ReferenceDateXpath = "$.TxnDateTime",
                    ReferenceDateName = "TxnDateTime"
                }
            };

            model.Services.CacheService.CacheCallbackPublishSubscribe ??=
                new Jube.Cache.Resp.CacheCallbackPublishSubscribe(
                    new System.Collections.Concurrent.ConcurrentDictionary<Guid,
                        System.Threading.Tasks.TaskCompletionSource<Jube.Cache.Resp.Callback.Callback>>(),
                    model.Services.Log, "ingestion-audit", new FakeHybridResilientRespDatabase());

            if (queues)
            {
                model.ConcurrentQueues.PersistToDatabaseAsync = TestRespMessageQueues.Archive(Owner(model));
            }

            model.Snapshot.ModelGatewayRules.Add(gateway ?? new EntityModelGatewayRule
            {
                EntityAnalysisModelGatewayRuleId = 1,
                Name = "All",
                GatewaySample = 1.1,
                GatewayRuleCompileDelegate = (_, _, _, _, _) => true
            });

            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot).Build());

            return model;
        }

        public static RespMessageQueueOwner Owner(EntityAnalysisModel model)
        {
            return new RespMessageQueueOwner(model.Instance.TenantRegistryId, model.Instance.Guid);
        }

        public static MemoryStream Stream(string json = Body)
        {
            return new MemoryStream(Encoding.UTF8.GetBytes(json));
        }

        public static string BodyFor(int n)
        {
            return $$"""{"TxnId":"T-{{n}}","TxnDateTime":"2024-06-15T12:00:00Z"}""";
        }
    }
}