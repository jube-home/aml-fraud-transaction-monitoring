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

namespace Jube.Data.Query.GetProcessCaseScopeQuery
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Async;
    using Poco;

    public class GetProcessCaseScopeQuery(DbContext dbContext, int tenantRegistryId, string userName)
    {
        public IQueryable<Case> TenantCases()
        {
            return from c in dbContext.Case
                   join w in dbContext.CaseWorkflow on c.CaseWorkflowGuid equals w.Guid
                   from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId).DefaultIfEmpty()
                   where (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                         && (w.Deleted == 0 || w.Deleted == null)
                   select c;
        }

        public IQueryable<Case> VisibleCases()
        {
            var user = userName;

            return from c in TenantCases()
                   where dbContext.CaseWorkflowRole
                             .Where(r => r.CaseWorkflowGuid == c.CaseWorkflowGuid && (r.Deleted == 0 || r.Deleted == null))
                             .Any(r => dbContext.RoleRegistry
                                 .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                 .Any(rr => dbContext.UserRegistry
                                     .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == user)))
                         && dbContext.CaseWorkflowStatusRole
                             .Where(r => r.CaseWorkflowStatusGuid == c.CaseWorkflowStatusGuid
                                         && (r.Deleted == 0 || r.Deleted == null))
                             .Any(r => dbContext.RoleRegistry
                                 .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                                 .Any(rr => dbContext.UserRegistry
                                     .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == user)))
                   select c;
        }

        public IQueryable<string> HiddenBusinessKeys()
        {
            var visible = VisibleCases().Select(c => c.Id);

            return from c in TenantCases()
                   where !visible.Contains(c.Id)
                   select Sql.ConvertTo<string>.From(c.Id);
        }

        public async Task<HashSet<int>> VisibleIdsAsync(IReadOnlyCollection<int> ids, CancellationToken token = default)
        {
            if (ids.Count == 0)
            {
                return [];
            }

            var list = ids.ToList();

            return [.. await VisibleCases().Where(c => list.Contains(c.Id)).Select(c => c.Id).ToListAsync(token)
                .ConfigureAwait(false)];
        }

        public async Task<HashSet<int>> HiddenIdsAsync(IReadOnlyCollection<int> ids, CancellationToken token = default)
        {
            if (ids.Count == 0)
            {
                return [];
            }

            var list = ids.ToList();
            var existing = await TenantCases().Where(c => list.Contains(c.Id)).Select(c => c.Id).ToListAsync(token)
                .ConfigureAwait(false);

            var visible = await VisibleIdsAsync(list, token).ConfigureAwait(false);

            return [.. existing.Where(id => !visible.Contains(id))];
        }
    }
}
