/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetSeedAnchorsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.EntityApproval;
using Jube.Service.Process.Models;
using LinqToDB;
using log4net;

namespace Jube.Service.Process.Library
{
    public sealed class ApprovalProcessDemonstrationStarter(
        DbContext dbContext,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        ILog log)
    {
        public const string Maker = "Analyst";
        public const string ChangeName = "approval_demonstration";

        private const EntityApprovalKind Kind = EntityApprovalKind.EntityAnalysisModelRequestXPath;

        public async Task<bool> StartAsync(CancellationToken token = default)
        {
            var health = await engine.CheckHealthAsync(token).ConfigureAwait(false);

            if (!health.Reachable || !health.Authenticated)
            {
                return false;
            }

            var anchors = await new GetSeedAnchorsQuery(dbContext).ExecuteAsync(token).ConfigureAwait(false);

            if (anchors.TenantRegistryId is null || anchors.EntityAnalysisModelId is null
                                                 || anchors.EntityAnalysisModelGuid is null)
            {
                return false;
            }

            var tenant = anchors.TenantRegistryId.Value;
            var modelId = anchors.EntityAnalysisModelId.Value;

            var binding = await new ProcessBindingRepository(dbContext, tenant, Maker)
                .GetByEntityAsync((short)ProcessBindingEntityKind.Model, anchors.EntityAnalysisModelGuid.Value,
                    EntityApprovalService.ApprovalDecision, token).ConfigureAwait(false);

            if (binding is null || !binding.Enabled)
            {
                return false;
            }

            var changes = new EntityAnalysisModelRequestXpathRepository(dbContext, tenant);

            var exists = await changes
                .ExistsByEntityAnalysisModelIdNameIncludingDeletedAsync(modelId, ChangeName, token)
                .ConfigureAwait(false);

            if (exists)
            {
                await changes.SetGuidWhereEmptyByEntityAnalysisModelIdNameAsync(modelId, ChangeName, token)
                    .ConfigureAwait(false);

                return false;
            }

            var maker = await new UserRegistryRepository(dbContext, tenant).GetByNameAsync(Maker, token)
                .ConfigureAwait(false);

            if (maker is null)
            {
                return false;
            }

            var entityId = await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisModelRequestXpath
            {
                EntityAnalysisModelId = modelId,
                Guid = Guid.NewGuid(),
                Name = ChangeName,
                DataTypeId = 1,
                XPath = "$.approvalDemonstration",
                Active = 1,
                Locked = 0,
                Version = 1,
                CreatedUser = Maker,
                CreatedDate = DateTime.UtcNow,
                Deleted = 0
            }, token: token).ConfigureAwait(false);

            var key = ApprovalProcessService.BusinessKey(Kind, entityId, 1);

            await new ProcessStarter(dbContext, tenant, engine, tenantMapper).StartAsync(
                new StartProcessCommand(binding.DefinitionKey, key, $"demonstration:{key}",
                    new Dictionary<string, object?>
                    {
                        ["approvalKind"] = (int)Kind,
                        ["approvalKindName"] = Kind.ToString(),
                        ["entityId"] = entityId,
                        ["version"] = 1,
                        ["modelId"] = modelId,
                        ["maker"] = Maker,
                        ["requester"] = Maker,
                        ["requiredApprovers"] = Math.Max(1, binding.RequiredApprovers)
                    }, Maker, null), token).ConfigureAwait(false);

            log.Info(
                $"ApprovalProcessDemonstration: change {entityId} on model {modelId} sent to '{binding.DefinitionKey}'.");

            return true;
        }
    }
}