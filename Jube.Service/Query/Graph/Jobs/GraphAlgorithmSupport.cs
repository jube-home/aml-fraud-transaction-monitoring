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

using Jube.Data.Context;
using Jube.Data.Query.AcquireTransactionAdvisoryLockQuery;
using Jube.Data.Query.GetGraphEdgeListForAlgorithmsQuery;
using Jube.Data.Query.ReleaseAdvisoryLockQuery;
using Jube.Data.Query.TryAcquireAdvisoryLockQuery;
using Jube.Data.Repository;
using Jube.Analytics.Graph.Model;

namespace Jube.Service.Query.Graph.Jobs
{
    internal static class GraphAlgorithmSupport
    {
        private const int TenantWriterLockNamespace = 7304022;

        public static async Task<T> WithTenantWriterLockAsync<T>(DbContext dbContext, int tenant,
            Func<Task<T>> write, CancellationToken token)
        {
            var ownsTransaction = dbContext.Transaction == null;

            if (ownsTransaction)
            {
                await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);
            }

            try
            {
                await new AcquireTransactionAdvisoryLockQuery(dbContext)
                    .ExecuteAsync(TenantWriterLockNamespace, tenant, token).ConfigureAwait(false);

                var written = await write().ConfigureAwait(false);

                if (ownsTransaction)
                {
                    await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);
                }

                return written;
            }
            catch
            {
                if (ownsTransaction)
                {
                    await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);
                }

                throw;
            }
        }

        public static Task<List<int>> TenantsAsync(DbContext dbContext, CancellationToken token)
        {
            return new GraphRegistryRepository(dbContext, 0).ListTenantRegistryIdAllTenantsActiveOnlyAsync(token);
        }

        public static Task<bool> TryLockAsync(DbContext dbContext, string cycle, int tenant, CancellationToken token)
        {
            return new TryAcquireAdvisoryLockQuery(dbContext).ExecuteAsync($"Graph:{cycle}:{tenant}", token);
        }

        public static Task UnlockAsync(DbContext dbContext, string cycle, int tenant, CancellationToken token)
        {
            return new ReleaseAdvisoryLockQuery(dbContext).ExecuteAsync($"Graph:{cycle}:{tenant}", token);
        }

        public static async Task<(CompressedGraph Undirected, CompressedGraph Directed,
                List<GetGraphEdgeListForAlgorithmsQueryDto> Edges)>
            LoadAsync(DbContext dbContext, int tenant, int maximumEdges, CancellationToken token)
        {
            var edges = await new GetGraphEdgeListForAlgorithmsQuery(dbContext)
                .ExecuteAsync(tenant, maximumEdges, token)
                .ConfigureAwait(false);
            var tuples = edges.Select(e => (e.FromNodeId, e.ToNodeId, Math.Max(e.Weight, 1e-6f), (byte)e.KindId))
                .ToList();

            return (CompressedGraphBuilder.FromEdges(tuples, true), CompressedGraphBuilder.FromEdges(tuples, false),
                edges);
        }
    }
}