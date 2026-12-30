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

namespace Jube.Data.Query.GetEntityAnalysisModelApiUsersQuery
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Async;

    public class GetEntityAnalysisModelApiUsersQuery(DbContext dbContext)
    {
        public async Task<IEnumerable<GetEntityAnalysisModelApiUsersQueryDto>> ExecuteAsync(int id,
            CancellationToken token = default)
        {
            return await (
                    from u in dbContext.UserRegistry
                    join rr in dbContext.RoleRegistry on u.RoleRegistryGuid equals rr.Guid
                    join r in dbContext.EntityAnalysisModelRole on rr.Guid equals r.RoleRegistryGuid
                    join w in dbContext.EntityAnalysisModel on r.EntityAnalysisModelGuid equals w.Guid
                    where w.Id == id && w.Active == 1
                    where w.Deleted == 0 || w.Deleted == null
                    where w.TenantRegistryId == rr.TenantRegistryId
                    where u.Active == 1
                    where u.Deleted == 0 || u.Deleted == null
                    where rr.Deleted == 0 || rr.Deleted == null
                    where r.Deleted == 0 || r.Deleted == null
                    where rr.Active == 1 || dbContext.UserRegistryApiKey.Any(k =>
                        k.UserRegistryId == u.Id && (k.Deleted == 0 || k.Deleted == null))
                    select new GetEntityAnalysisModelApiUsersQueryDto
                    {
                        Username = u.Name,
                        HoldsApiKey = dbContext.UserRegistryApiKey.Any(k =>
                            k.UserRegistryId == u.Id && (k.Deleted == 0 || k.Deleted == null))
                    })
                .ToListAsync(token);
        }
    }
}