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
using Jube.Data.Query.GetGraphHubCandidatesQuery;
using Jube.Data.Query.GetGraphHubThresholdsQuery;
using Jube.Data.Query.UpdateGraphNodeDegreesQuery;
using Jube.Data.Query.UpdateGraphEdgeRestrictedQuery;
using Jube.Data.Query.ClearGraphNodeHubsQuery;
using Jube.Data.Query.UpdateGraphEdgeHubsQuery;
using Jube.Data.Query.UpdateGraphEdgeSpecificityQuery;
using Jube.Data.Query.UpdateGraphEdgeWeightQuery;
using Jube.Data.Query.UpdateGraphNodeHubNeighbourCountQuery;
using Jube.Data.Query.UpdateGraphNodeHubsQuery;
using Jube.Data.Repository;
using Jube.Service.Query.Graph.Jobs.Models;
using log4net;

namespace Jube.Service.Query.Graph.Jobs
{
    public sealed class GraphHubJob(
        ConnectionStringSource connectionString,
        ILog log,
        double percentile,
        int minimumDegree)
    {
        public async Task<GraphHubResult> RunOnceAsync(CancellationToken token = default)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString,
                log);
            var tenants = await new GraphRegistryRepository(dbContext, 0)
                .ListTenantRegistryIdAllTenantsActiveOnlyAsync(token).ConfigureAwait(false);
            var hubs = 0;
            var reweighted = 0;

            Exception? failure = null;

            foreach (var tenant in tenants.OrderBy(t => t))
            {
                token.ThrowIfCancellationRequested();

                try
                {
                    var outcome = await RunTenantAsync(dbContext, tenant, token).ConfigureAwait(false);
                    hubs += outcome.Hubs;
                    reweighted += outcome.Edges;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failure = ex;
                    log.Error($"GraphHubJob: the hubs of tenant {tenant} failed.", ex);
                }
            }

            return new GraphHubResult(tenants.Count, hubs, reweighted, failure);
        }

        public Task<(int Hubs, int Edges)> RunTenantAsync(DbContext dbContext, int tenant,
            CancellationToken token = default)
        {
            return GraphAlgorithmSupport.WithTenantWriterLockAsync(dbContext, tenant,
                () => RecomputeTenantAsync(dbContext, tenant, token), token);
        }

        private async Task<(int Hubs, int Edges)> RecomputeTenantAsync(DbContext dbContext, int tenant,
            CancellationToken token)
        {
            await new UpdateGraphEdgeRestrictedQuery(dbContext).ExecuteAsync(tenant, token).ConfigureAwait(false);
            await new UpdateGraphNodeDegreesQuery(dbContext).ExecuteAsync(tenant, token).ConfigureAwait(false);
            var definitions = (await new GraphRegistryEdgeRepository(dbContext, tenant)
                .GetOrderByIdActiveOnlyAsync(token)
                .ConfigureAwait(false)).ToDictionary(d => d.Guid);
            var thresholds = (await new GetGraphHubThresholdsQuery(dbContext).ExecuteAsync(tenant, percentile, token)
                    .ConfigureAwait(false))
                .ToDictionary(t => t.Definition, t => t.Percentile);
            var candidates = await new GetGraphHubCandidatesQuery(dbContext).ExecuteAsync(tenant, 2, token)
                .ConfigureAwait(false);
            var hubs = new List<(long Node, Guid Def)>();

            foreach (var candidate in candidates)
            {
                if (!definitions.TryGetValue(candidate.Definition, out var definition))
                {
                    continue;
                }

                var threshold = definition.HubThreshold
                                ?? Math.Max(minimumDegree,
                                    (int)Math.Ceiling(thresholds.GetValueOrDefault(candidate.Definition,
                                        double.MaxValue)));

                if (candidate.DistinctFrom > threshold)
                {
                    hubs.Add((candidate.ToNodeId, candidate.Definition));
                }
            }

            await new ClearGraphNodeHubsQuery(dbContext).ExecuteAsync(tenant, token).ConfigureAwait(false);

            if (hubs.Count > 0)
            {
                await new UpdateGraphNodeHubsQuery(dbContext)
                    .ExecuteAsync(tenant, [.. hubs.Select(h => h.Node)], [.. hubs.Select(h => h.Def)], token)
                    .ConfigureAwait(false);
            }

            await new UpdateGraphEdgeHubsQuery(dbContext).ExecuteAsync(tenant, token).ConfigureAwait(false);
            await new UpdateGraphEdgeSpecificityQuery(dbContext).ExecuteAsync(tenant, token).ConfigureAwait(false);
            var edges = await new UpdateGraphEdgeWeightQuery(dbContext).ExecuteAsync(tenant, token)
                .ConfigureAwait(false);
            await new UpdateGraphNodeHubNeighbourCountQuery(dbContext).ExecuteAsync(tenant, token)
                .ConfigureAwait(false);

            return (hubs.Select(h => h.Node).Distinct().Count(), edges);
        }
    }
}