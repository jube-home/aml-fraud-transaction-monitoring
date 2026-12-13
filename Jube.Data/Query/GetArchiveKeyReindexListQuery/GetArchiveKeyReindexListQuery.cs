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

namespace Jube.Data.Query.GetArchiveKeyReindexListQuery
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Async;

    public class GetArchiveKeyReindexListQuery(DbContext dbContext)
    {
        public Task<List<GetArchiveKeyReindexListQueryDto>> ExecuteAsync(
            GetArchiveKeyReindexListQueryFilter filter, CancellationToken token = default)
        {
            var rows = dbContext.ArchiveKeyReindex.Where(w => w.Deleted == 0);

            if (filter.TenantRegistryId.HasValue)
            {
                var tenant = filter.TenantRegistryId.Value;
                rows = rows.Where(w => w.TenantRegistryId == tenant);
            }

            if (filter.Guid.HasValue)
            {
                var guid = filter.Guid.Value;
                rows = rows.Where(w => w.Guid == guid);
            }

            if (filter.SourceKindId.HasValue && filter.SourceGuid.HasValue)
            {
                var kind = filter.SourceKindId.Value;
                var source = filter.SourceGuid.Value;
                rows = rows.Where(w => w.SourceKindId == kind && w.SourceGuid == source);
            }

            if (filter.StatusId.HasValue)
            {
                var status = filter.StatusId.Value;
                rows = rows.Where(w => w.StatusId == status);
            }

            var models = dbContext.EntityAnalysisModel.Where(w => w.Deleted == null || w.Deleted == 0);

            if (!filter.EntityAnalysisModelGuid.HasValue)
            {
                return ProjectAsync();
            }

            var modelGuid = filter.EntityAnalysisModelGuid.Value;
            models = models.Where(w => w.Guid == modelGuid);

            return ProjectAsync();

            Task<List<GetArchiveKeyReindexListQueryDto>> ProjectAsync()
            {
                return (from r in rows
                        join m in models on r.EntityAnalysisModelId equals m.Id
                        join t in dbContext.TenantRegistry on r.TenantRegistryId equals t.Id
                        orderby r.Id
                        select new GetArchiveKeyReindexListQueryDto
                        {
                            Row = r,
                            EntityAnalysisModelGuid = m.Guid,
                            EntityAnalysisModelName = m.Name,
                            TenantName = t.Name
                        })
                    .Take(filter.Take).ToListAsync(token);
            }
        }
    }
}