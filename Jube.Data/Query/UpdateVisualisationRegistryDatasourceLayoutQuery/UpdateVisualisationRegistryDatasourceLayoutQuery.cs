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

namespace Jube.Data.Query.UpdateVisualisationRegistryDatasourceLayoutQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using CreateOrUpdateVisualisationRegistryDatasourceWithValidationQuery;
    using Helpers;
    using LinqToDB;
    using LinqToDB.Async;
    using Poco;

    public class UpdateVisualisationRegistryDatasourceLayoutQuery(
        DbContext dbContext,
        int tenantRegistryId,
        string userName)
    {
        public async Task<List<UpdateVisualisationRegistryDatasourceLayoutQueryDto>> ExecuteAsync(
            int visualisationRegistryId, IReadOnlyList<UpdateVisualisationRegistryDatasourceLayoutQueryDto> tiles,
            CancellationToken token = default)
        {
            var ids = tiles.Select(t => t.Id).ToList();

            var existing = await dbContext.VisualisationRegistryDatasource
                .Where(w => w.VisualisationRegistry.TenantRegistryId == tenantRegistryId
                            && w.VisualisationRegistryId == visualisationRegistryId
                            && ids.Contains(w.Id)
                            && (w.Deleted == 0 || w.Deleted == null)
                            && (w.Locked == 0 || w.Locked == null))
                .ToListAsync(token).ConfigureAwait(false);

            if (existing.Count != ids.Count)
            {
                throw new KeyNotFoundException();
            }

            var saved = new List<UpdateVisualisationRegistryDatasourceLayoutQueryDto>();
            var now = DateTime.UtcNow;

            await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

            try
            {
                foreach (var tile in tiles)
                {
                    var row = existing.Single(s => s.Id == tile.Id);

                    await OptimisticConcurrency.ClaimAsync<VisualisationRegistryDatasource>(dbContext, row.Id,
                        tile.Version, row.Version, token).ConfigureAwait(false);

                    var audit = VisualisationRegistryDatasourceVersionMapper.ToVersion(row);
                    audit.VisualisationRegistryDatasourceId = row.Id;

                    row.ColumnStart = tile.ColumnStart;
                    row.RowStart = tile.RowStart;
                    row.ColumnSpan = tile.ColumnSpan;
                    row.RowSpan = tile.RowSpan;
                    row.Priority = tile.Priority;
                    row.Version = row.Version.GetValueOrDefault() + 1;
                    row.UpdatedUser = userName;
                    row.UpdatedDate = now;

                    await dbContext.UpdateAsync(row, token: token).ConfigureAwait(false);
                    await dbContext.InsertAsync(audit, token: token).ConfigureAwait(false);

                    saved.Add(new UpdateVisualisationRegistryDatasourceLayoutQueryDto
                    {
                        Id = row.Id,
                        Version = row.Version.GetValueOrDefault(),
                        ColumnStart = row.ColumnStart,
                        RowStart = row.RowStart,
                        ColumnSpan = row.ColumnSpan.GetValueOrDefault(),
                        RowSpan = row.RowSpan.GetValueOrDefault(),
                        Priority = row.Priority.GetValueOrDefault()
                    });
                }

                await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);
            }
            catch
            {
                await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);
                throw;
            }

            return saved;
        }
    }
}
