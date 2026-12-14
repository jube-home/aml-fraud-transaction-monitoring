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

using System.Globalization;
using Jube.Data.Query.ClearGraphNodeStaleCommunityMetricsQuery;
using Jube.Data.Query.UpdateGraphNodeCommunityMetricsQuery;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetGraphCommunityLabelsQuery;
using Jube.Data.Query.GetGraphConfirmedSeedsQuery;
using Jube.Data.Repository;
using Jube.Analytics.Graph.Algorithms;
using Jube.Service.Query.Graph.Jobs.Models;
using log4net;

namespace Jube.Service.Query.Graph.Jobs
{
    public sealed class GraphCommunityJob(
        ConnectionStringSource connectionString,
        ILog log,
        double resolution,
        int maximumEdges)
    {
        public const int MinimumCommunitySize = 3;
        private const string Cycle = "Communities";

        public async Task<GraphCommunityResult> RunOnceAsync(CancellationToken token = default)
        {
            await using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString, log);
            var tenants = await GraphAlgorithmSupport.TenantsAsync(dbContext, token).ConfigureAwait(false);
            var nodes = 0;
            var communities = 0;
            string? skipped = null;
            Exception? failure = null;

            foreach (var tenant in tenants)
            {
                token.ThrowIfCancellationRequested();

                if (!await GraphAlgorithmSupport.TryLockAsync(dbContext, Cycle, tenant, token).ConfigureAwait(false))
                {
                    skipped = $"tenant {tenant} locked";

                    continue;
                }

                try
                {
                    var outcome = await RunTenantAsync(dbContext, tenant, token).ConfigureAwait(false);
                    nodes += outcome.Nodes;
                    communities += outcome.Communities;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failure = ex;
                    log.Error($"GraphCommunityJob: the communities of tenant {tenant} failed.", ex);
                }
                finally
                {
                    await GraphAlgorithmSupport.UnlockAsync(dbContext, Cycle, tenant, CancellationToken.None)
                        .ConfigureAwait(false);
                }
            }

            return new GraphCommunityResult(tenants.Count, nodes, communities, skipped, failure);
        }

        public async Task<(int Nodes, int Communities)> RunTenantAsync(DbContext dbContext, int tenant,
            CancellationToken token = default)
        {
            var ownsTransaction = dbContext.Transaction == null;

            if (ownsTransaction)
            {
                await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);
            }

            try
            {
                var outcome = await RecomputeTenantAsync(dbContext, tenant, token).ConfigureAwait(false);

                if (ownsTransaction)
                {
                    await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);
                }

                return outcome;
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

        internal static double Density(int inside, int size)
        {
            return size < 2 ? 0 : inside / ((double)size * (size - 1));
        }

        private async Task<(int Nodes, int Communities)> RecomputeTenantAsync(DbContext dbContext, int tenant,
            CancellationToken token)
        {
            var (graph, directed, _) = await GraphAlgorithmSupport.LoadAsync(dbContext, tenant, maximumEdges, token)
                .ConfigureAwait(false);
            var repository = new GraphCommunityRepository(dbContext, tenant);
            await repository.MarkAllDeletedAsync(token).ConfigureAwait(false);

            if (graph.NodeCount == 0)
            {
                await new ClearGraphNodeStaleCommunityMetricsQuery(dbContext)
                    .ExecuteAsync(tenant, DateTime.UtcNow, token).ConfigureAwait(false);

                return (0, 0);
            }

            var (component, componentSizes) = UnionFind.Components(graph);
            var (community, _) = Louvain.Communities(graph, resolution);
            var cores = KCore.CoreNumbers(graph);
            var pageRank = PageRank.Compute(directed);
            var (hub, authority) = Hits.Compute(directed);
            var (_, clustering) = Triangles.Count(graph);
            var seeds = (await new GetGraphConfirmedSeedsQuery(dbContext).ExecuteAsync(tenant, token)
                    .ConfigureAwait(false))
                .ToDictionary(s => s.NodeId);
            var tenantClosed = seeds.Values.Sum(s => s.Closed);
            var tenantRate = tenantClosed == 0
                ? (double?)null
                : seeds.Values.Sum(s => s.Confirmed) / (double)tenantClosed;
            var componentRoot = new Dictionary<int, long>();
            var communityRows = new Dictionary<int, long>();
            var now = DateTime.UtcNow;
            var written = 0;

            foreach (var group in Enumerable.Range(0, graph.NodeCount).GroupBy(i => community[i])
                         .Where(g => g.Count() >= MinimumCommunitySize).OrderBy(g => g.Min(i => graph.NodeIds[i])))
            {
                var members = group.ToArray();
                var memberSet = members.ToHashSet();
                var inside = 0;

                foreach (var u in members)
                {
                    for (var p = graph.Offsets[u]; p < graph.Offsets[u + 1]; p++)
                    {
                        if (memberSet.Contains(graph.Neighbours[p]))
                        {
                            inside++;
                        }
                    }
                }

                var size = members.Length;
                var density = Density(inside, size);
                var confirmed = members.Sum(i => seeds.TryGetValue(graph.NodeIds[i], out var s) ? s.Confirmed : 0);
                var closed = members.Sum(i => seeds.TryGetValue(graph.NodeIds[i], out var s) ? s.Closed : 0);
                var rate = closed == 0 ? (double?)null : confirmed / (double)closed;
                var ids = members.Select(i => graph.NodeIds[i]).ToArray();
                var labels = await new GetGraphCommunityLabelsQuery(dbContext).ExecuteAsync(ids, 3, token)
                    .ConfigureAwait(false);
                var id = await repository.InsertAsync(new GraphCommunity
                {
                    TenantRegistryId = tenant, Size = size, Density = density, ConfirmedCount = confirmed,
                    ClosedCount = closed, ConfirmedRate = rate,
                    TenantRateRatio = rate.HasValue && tenantRate is > 0 ? rate / tenantRate : null,
                    Label = string.Join(", ",
                        labels.Select(l => string.Format(CultureInfo.InvariantCulture, "{0} x{1}", l.Key, l.Count))),
                    ComputedDate = now, Deleted = 0
                }, token).ConfigureAwait(false);
                communityRows[group.Key] = id;
                written++;
            }

            for (var i = 0; i < graph.NodeCount; i++)
            {
                if (!componentRoot.TryGetValue(component[i], out var root) || graph.NodeIds[i] < root)
                {
                    componentRoot[component[i]] = graph.NodeIds[i];
                }
            }

            const int chunk = 50000;

            for (var start = 0; start < graph.NodeCount; start += chunk)
            {
                var slice = Enumerable.Range(start, Math.Min(chunk, graph.NodeCount - start)).ToArray();
                await new UpdateGraphNodeCommunityMetricsQuery(dbContext).ExecuteAsync(
                    tenant,
                    now,
                    [.. slice.Select(i => graph.NodeIds[i])],
                    [.. slice.Select(i => componentRoot[component[i]])],
                    [.. slice.Select(i => componentSizes[component[i]])],
                    [.. slice.Select(i => communityRows.TryGetValue(community[i], out var c) ? c : (long?)null)],
                    [.. slice.Select(i => cores[i])],
                    [.. slice.Select(i => pageRank[i])],
                    [.. slice.Select(i => hub[i])],
                    [.. slice.Select(i => authority[i])],
                    [.. slice.Select(i => clustering[i])],
                    token).ConfigureAwait(false);
            }

            await new ClearGraphNodeStaleCommunityMetricsQuery(dbContext).ExecuteAsync(tenant, now, token)
                .ConfigureAwait(false);

            return (graph.NodeCount, written);
        }
    }
}