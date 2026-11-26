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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Query.GetRunningProcessInstancePoliciesByBusinessKeyQuery
{
    public class GetRunningProcessInstancePoliciesByBusinessKeyQuery(DbContext dbContext, int tenantRegistryId)
    {
        public Task<List<RunningInstancePolicy>> ExecuteAsync(
            string businessKey, CancellationToken token = default)
        {
            return (from i in dbContext.ProcessInstance
                    join h in dbContext.ProcessHook on i.HookId equals h.Id
                    from b in dbContext.ProcessBinding.Where(x => x.Id == h.BindingId).DefaultIfEmpty()
                    where i.TenantRegistryId == tenantRegistryId && i.BusinessKey == businessKey && i.StateId == 1
                          && i.EngineInstanceId != null && h.CompletionPolicyId != 0
                    select new RunningInstancePolicy
                    {
                        InstanceId = i.Id,
                        DefinitionKey = i.DefinitionKey,
                        BusinessKey = i.BusinessKey,
                        EngineInstanceId = i.EngineInstanceId,
                        Policy = h.CompletionPolicyId,
                        StatusGuid = b != null && b.EntityKindId == 3 ? b.EntityGuid : (Guid?)null
                    }).ToListAsync(token);
        }
    }
}
