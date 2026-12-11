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

namespace Jube.Data.Query.GetModelApprovalRequirementsQuery
{
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using GetApprovedEntityQuery;
    using LinqToDB.Async;
    using Poco;
    using Repository.Models;

    public class GetModelApprovalRequirementsQuery(DbContext dbContext, int tenantRegistryId)
    {
        public async Task<ApprovalRequirements> ExecuteAsync(int entityAnalysisModelId,
            ApprovalRequirements defaults, CancellationToken token = default)
        {
            var current = await dbContext.EntityAnalysisModel
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Id == entityAnalysisModelId)
                .ToListAsync(token).ConfigureAwait(false);

            var approved = await new GetApprovedEntityQuery<EntityAnalysisModel, EntityAnalysisModelVersion>(
                    dbContext, EntityApprovalKind.EntityAnalysisModel,
                    nameof(EntityAnalysisModelVersion.EntityAnalysisModelId), tenantRegistryId)
                .ExecuteAsync(current, token).ConfigureAwait(false);

            return defaults.WithModel(approved.FirstOrDefault()?.ApprovalRequirements);
        }
    }
}
