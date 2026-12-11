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
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.Helpers;
using Jube.Test.Infrastructure;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Pipeline.Support
{
    public static class AuditPipelineModel
    {
        public const string Body =
            """{"TxnId":"T-1","TxnDateTime":"2024-06-15T12:00:00Z","AccountId":"GRP7-000123","Currency":"usd"}""";

        public static EntityAnalysisModel Create(EntityModelGatewayRule.Match gateway, TestLog log,
            out FakeHybridResilientRespDatabase resp, Dictionary<string, string>? settings = null)
        {
            var model = new EntityAnalysisModel
            {
                JsonSerializationHelper = new JsonSerializationHelper(),
                ConcurrentQueues = { PersistToDatabaseAsync = TestRespMessageQueues.Archive() },
                Instance = { Name = "Audit", Id = 1, TenantRegistryId = 1, Guid = Guid.NewGuid() },
                Services =
                {
                    CacheService = TestCacheService.Create(out resp, log),
                    Log = log,
                    JubeEnvironment = TestDynamicEnvironment.Create(settings ?? new Dictionary<string, string>())
                },
                References =
                {
                    EntryXPath = "$.TxnId",
                    EntryName = "TxnId",
                    ReferenceDateXpath = "$.TxnDateTime",
                    ReferenceDateName = "TxnDateTime"
                }
            };

            model.Snapshot.EntityAnalysisModelRequestXPaths.Add(new EntityAnalysisModelRequestXPath
            {
                Name = "AccountId", XPath = "$.AccountId", DataTypeId = 1
            });

            model.Snapshot.ModelGatewayRules.Add(new EntityModelGatewayRule
            {
                EntityAnalysisModelGatewayRuleId = 1,
                Name = "All",
                GatewaySample = 1.1,
                GatewayRuleCompileDelegate = gateway
            });

            return model;
        }

        public static void Publish(EntityAnalysisModel model)
        {
            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot).Build());
        }
    }
}
