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

namespace Jube.Data.Query.RenameVisualisationRegistryParameterQuery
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
    using Models;
    using Naming;
    using Poco;
    using Reporting;
    using Repository;

    public class RenameVisualisationRegistryParameterQuery(
        DbContext dbContext,
        int tenantRegistryId,
        string userName)
    {
        public async Task<RenameVisualisationRegistryParameterQueryDto> ExecuteAsync(
            VisualisationRegistryParameter model, CancellationToken token = default)
        {
            await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

            try
            {
                var existing = await dbContext.VisualisationRegistryParameter
                    .FirstOrDefaultAsync(w => w.VisualisationRegistry.TenantRegistryId == tenantRegistryId
                                              && w.Id == model.Id
                                              && (w.Deleted == 0 || w.Deleted == null)
                                              && (w.Locked == 0 || w.Locked == null), token)
                    .ConfigureAwait(false);

                if (existing == null)
                {
                    throw new KeyNotFoundException();
                }

                var from = TokenName.Escape(existing.Name);
                var to = TokenName.Escape(model.Name);

                var tiles = await dbContext.VisualisationRegistryDatasource
                    .Where(w => w.VisualisationRegistry.TenantRegistryId == tenantRegistryId
                                && w.VisualisationRegistryId == existing.VisualisationRegistryId
                                && (w.Deleted == 0 || w.Deleted == null))
                    .OrderBy(o => o.Id)
                    .ToListAsync(token).ConfigureAwait(false);

                var rewrites = new List<(VisualisationRegistryDatasource Tile, string Command)>();

                foreach (var tile in tiles)
                {
                    var refusal = Plan(tile, from, to, rewrites);

                    if (refusal == RenameVisualisationRegistryParameterRefusal.None)
                    {
                        continue;
                    }

                    await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);

                    return new RenameVisualisationRegistryParameterQueryDto
                    {
                        Refusal = refusal,
                        TileName = tile.Name
                    };
                }

                model.Name = to;

                var saved = await new VisualisationRegistryParameterRepository(dbContext, userName)
                    .UpdateAsync(model, token).ConfigureAwait(false);

                var now = DateTime.UtcNow;
                var rewritten = new List<int>();

                foreach (var (tile, command) in rewrites)
                {
                    await OptimisticConcurrency.ClaimAsync<VisualisationRegistryDatasource>(dbContext, tile.Id,
                        tile.Version, tile.Version, token).ConfigureAwait(false);

                    var audit = VisualisationRegistryDatasourceVersionMapper.ToVersion(tile);
                    audit.VisualisationRegistryDatasourceId = tile.Id;

                    tile.Command = command;
                    tile.Version = tile.Version.GetValueOrDefault() + 1;
                    tile.UpdatedUser = userName;
                    tile.UpdatedDate = now;

                    await dbContext.UpdateAsync(tile, token: token).ConfigureAwait(false);
                    await dbContext.InsertAsync(audit, token: token).ConfigureAwait(false);

                    rewritten.Add(tile.Id);
                }

                await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);

                return new RenameVisualisationRegistryParameterQueryDto
                {
                    Parameter = saved,
                    RewrittenTileIds = rewritten
                };
            }
            catch
            {
                await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);
                throw;
            }
        }

        private static RenameVisualisationRegistryParameterRefusal Plan(VisualisationRegistryDatasource tile,
            string from, string to, List<(VisualisationRegistryDatasource Tile, string Command)> rewrites)
        {
            var mentionsFrom = ParameterTokenRewriter.Mentions(tile.Command, from);
            var caseOnly = string.Equals(from, to, StringComparison.OrdinalIgnoreCase);

            if (!mentionsFrom && (caseOnly || !ParameterTokenRewriter.Mentions(tile.Command, to)))
            {
                return RenameVisualisationRegistryParameterRefusal.None;
            }

            IReadOnlyList<string> references;

            try
            {
                references = ParameterTokenRewriter.References(tile.Command);
            }
            catch (InvalidOperationException)
            {
                return mentionsFrom
                    ? RenameVisualisationRegistryParameterRefusal.TileNotRewritable
                    : RenameVisualisationRegistryParameterRefusal.None;
            }

            if (!caseOnly && references.Any(name => string.Equals(name, to, StringComparison.OrdinalIgnoreCase)))
            {
                return RenameVisualisationRegistryParameterRefusal.TokenInUse;
            }

            if (!references.Any(name => string.Equals(name, from, StringComparison.OrdinalIgnoreCase)))
            {
                return RenameVisualisationRegistryParameterRefusal.None;
            }

            if (tile.Locked == 1)
            {
                return RenameVisualisationRegistryParameterRefusal.LockedTile;
            }

            try
            {
                rewrites.Add((tile, ParameterTokenRewriter.Rewrite(tile.Command, from, to)));
            }
            catch (InvalidOperationException)
            {
                return RenameVisualisationRegistryParameterRefusal.TileNotRewritable;
            }

            return RenameVisualisationRegistryParameterRefusal.None;
        }
    }
}
