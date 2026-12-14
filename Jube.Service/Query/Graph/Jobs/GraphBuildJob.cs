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

using Jube.BackgroundJobs.PlatformHold;
using System.Globalization;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.AcquireTransactionAdvisoryLockQuery;
using Jube.Data.Query.GetGraphBuildPairsQuery;
using Jube.Data.Query.GetGraphBuildStartQuery;
using Jube.Data.Query.GetGraphBuildWindowQuery;
using Jube.Data.Query.GetGraphCaseNodesQuery;
using Jube.Data.Query.GetGraphEntryTenantsQuery;
using Jube.Data.Query.GetGraphReprocessedEntriesQuery;
using Jube.Data.Query.GetIndexValidByNameQuery;
using Jube.Data.Repository.Models;
using Jube.Data.Repository;
using Jube.Analytics.Graph.Weights;
using Jube.Service.Query.Graph.Jobs.Models;
using log4net;
using Jube.Data.Query.UpsertGraphNodesQuery;
using Jube.Data.Query.UpsertGraphEdgesQuery;
using Jube.Service.Repository.ArchiveKeyStatistics;

namespace Jube.Service.Query.Graph.Jobs
{
    public sealed class GraphBuildJob(
        ConnectionStringSource connectionString,
        ILog log,
        int batchSize,
        int maximumBatchesPerCycle,
        int retentionDays,
        double referenceAmount,
        bool requireArchiveKeyIndex)
    {
        public const string ArchiveKeyIndexName = "IX_ArchiveKey_EntryGuid";
        private const int ReprocessLimit = 500;
        private const int RecomputeEventLimit = 5000;
        private const int AdvisoryLockNamespace = 7304022;
        private static long tail;

        public async Task<GraphBuildResult> RunOnceAsync(CancellationToken token = default)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString,
                log);

            if (requireArchiveKeyIndex && !await IndexIsValidAsync(dbContext, token).ConfigureAwait(false))
            {
                return new GraphBuildResult(0, 0, 0, 0, 0, "WaitingForArchiveKeyIndex");
            }

            var current = await new ArchiveKeyRepository(dbContext).GetMaximumIdAsync(token).ConfigureAwait(false);
            var horizon = Interlocked.Exchange(ref tail, current);

            var tenants = await new GraphRegistryRepository(dbContext, 0)
                .ListTenantRegistryIdAllTenantsActiveOnlyAsync(token).ConfigureAwait(false);
            var definitions = 0;
            var batches = 0;
            long events = 0;
            var retracted = 0;
            var exhausted = false;

            Exception? failure = null;

            foreach (var tenant in tenants.OrderBy(t => t))
            {
                token.ThrowIfCancellationRequested();

                try
                {
                    var active = (await new GraphRegistryEdgeRepository(dbContext, tenant)
                            .GetOrderByIdActiveOnlyAsync(token)
                            .ConfigureAwait(false))
                        .Where(d => d is { KindId: 1 or 2 or 3, FromKey: not null, ToKey: not null })
                        .Select(d => new GraphBuildDefinition(d.Guid, d.KindId!.Value, d.HalfLifeDays ?? 90,
                            d.KindPrior ?? 1, d.Restricted ?? 0))
                        .ToList();

                    if (active.Count == 0)
                    {
                        continue;
                    }

                    definitions += active.Count;
                    var outcome = await BuildTenantAsync(dbContext, tenant, active, horizon, token)
                        .ConfigureAwait(false);
                    batches += outcome.Batches;
                    events += outcome.Events;
                    exhausted |= outcome.Batches >= maximumBatchesPerCycle;
                    retracted += await ReprocessTenantAsync(dbContext, tenant, active, token).ConfigureAwait(false);
                    batches += await BuildCaseNodesAsync(dbContext, tenant, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failure = ex;
                    log.Error($"GraphBuildJob: the build of tenant {tenant} failed.", ex);
                }
            }

            return new GraphBuildResult(tenants.Count, definitions, batches, events, retracted, null, failure,
                !exhausted && (horizon > 0 || current == 0));
        }

        public async Task<GraphQueueResult> ApplyQueuedAsync(IReadOnlyList<Guid> guids,
            CancellationToken token = default)
        {
            if (guids.Count == 0)
            {
                return new GraphQueueResult(0, 0, 0);
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString,
                log);
            var tenants = await new GetGraphEntryTenantsQuery(dbContext).ExecuteAsync([.. guids.Distinct()], token)
                .ConfigureAwait(false);
            long events = 0;
            var touched = 0;

            foreach (var group in tenants.GroupBy(t => t.TenantRegistryId).OrderBy(g => g.Key))
            {
                token.ThrowIfCancellationRequested();
                var active = await ActiveDefinitionsAsync(dbContext, group.Key, token).ConfigureAwait(false);

                if (active.Count == 0)
                {
                    continue;
                }

                touched++;
                var pairs = await new GetGraphBuildPairsQuery(dbContext).ExecuteAsync(group.Key,
                        [.. active.Select(d => d.Guid)],
                        [.. group.Select(g => g.EntityAnalysisModelInstanceEntryGuid).Distinct()], token)
                    .ConfigureAwait(false);
                events += (await ApplyAsync(dbContext, group.Key, active, pairs, token).ConfigureAwait(false)).Events;
            }

            return new GraphQueueResult(guids.Count, touched, events);
        }

        public async Task<int> BuildCaseNodesAsync(DbContext dbContext, int tenant, CancellationToken token = default)
        {
            var batches = 0;

            // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator, LoopCanBeConvertedToQuery
            foreach (var definition in await GraphCaseEdge.EnsureAsync(dbContext, tenant, token).ConfigureAwait(false))
            {
                batches += await BuildCaseNodesAsync(dbContext, tenant, definition.Guid, token).ConfigureAwait(false);
            }

            return batches;
        }

        private async Task<int> BuildCaseNodesAsync(DbContext dbContext, int tenant, Guid definitionGuid,
            CancellationToken token)
        {
            var states = new GraphBuildStateRepository(dbContext, tenant);
            var state = await states.GetOrInsertByGraphRegistryEdgeGuidAsync(definitionGuid, token)
                .ConfigureAwait(false);
            var batches = 0;

            while (batches < maximumBatchesPerCycle)
            {
                token.ThrowIfCancellationRequested();
                await PlatformHoldGate.WaitWithinRunAsync("GraphBuildJob:CaseNodesBatch", token).ConfigureAwait(false);
                var started = DateTime.UtcNow;
                var cases = await new GetGraphCaseNodesQuery(dbContext)
                    .ExecuteAsync(tenant, state.LastArchiveKeyId, batchSize, token).ConfigureAwait(false);

                if (cases.Count == 0)
                {
                    break;
                }

                var touches = cases.SelectMany(c => new[]
                    {
                        (GraphCaseEdge.NodeKey, c.CaseId.ToString(CultureInfo.InvariantCulture), c.CreatedDate),
                        (c.CaseKey, c.CaseKeyValue, c.CreatedDate)
                    })
                    .GroupBy(t => (t.Item1, t.Item2))
                    .Select(g => new GraphNodeTouch(g.Key.Item1, g.Key.Item2,
                        Milliseconds(g.Min(t => t.CreatedDate)), Milliseconds(g.Max(t => t.CreatedDate))))
                    .ToList();
                var nodeIds = await new UpsertGraphNodesQuery(dbContext, tenant).ExecuteAsync(touches, token)
                    .ConfigureAwait(false);
                var deltas = cases.Select(c =>
                {
                    var at = Milliseconds(c.CreatedDate);

                    return new GraphEdgeDelta(definitionGuid, GraphCaseEdge.KindId, 0,
                        nodeIds[(c.CaseKey, c.CaseKeyValue)],
                        nodeIds[(GraphCaseEdge.NodeKey, c.CaseId.ToString(CultureInfo.InvariantCulture))], 1, 0, at, at,
                        1,
                        0, at, GraphCaseEdge.HalfLifeDays, 1);
                }).ToList();
                await new UpsertGraphEdgesQuery(dbContext, tenant).ExecuteAsync(deltas, token).ConfigureAwait(false);
                state.LastArchiveKeyId = cases.Max(c => c.CaseId);
                state.Edges += deltas.Count;
                state.Nodes += touches.Count;
                state.LastRunDate = DateTime.UtcNow;
                state.LastBatchMilliseconds = (int)(DateTime.UtcNow - started).TotalMilliseconds;
                state.StateId = 1;
                state.Error = null;
                await states.UpdateAsync(state, token).ConfigureAwait(false);
                batches++;

                if (cases.Count < batchSize)
                {
                    break;
                }
            }

            return batches;
        }

        private static async Task<List<GraphBuildDefinition>> ActiveDefinitionsAsync(DbContext dbContext, int tenant,
            CancellationToken token)
        {
            return
            [
                .. (await new GraphRegistryEdgeRepository(dbContext, tenant).GetOrderByIdActiveOnlyAsync(token)
                    .ConfigureAwait(false))
                .Where(d => d is { KindId: 1 or 2 or 3, FromKey: not null, ToKey: not null })
                .Select(d => new GraphBuildDefinition(d.Guid, d.KindId!.Value, d.HalfLifeDays ?? 90,
                    d.KindPrior ?? 1, d.Restricted ?? 0))
            ];
        }

        public async Task<(int Batches, long Events)> BuildTenantAsync(DbContext dbContext, int tenant,
            IReadOnlyList<GraphBuildDefinition> definitions, long horizon = long.MaxValue,
            CancellationToken token = default)
        {
            var states = new GraphBuildStateRepository(dbContext, tenant);
            var byGuid = new Dictionary<Guid, GraphBuildState>();

            foreach (var definition in definitions)
            {
                byGuid[definition.Guid] = await states.GetOrInsertByGraphRegistryEdgeGuidAsync(definition.Guid, token)
                    .ConfigureAwait(false);
            }

            var unstarted = byGuid.Values.Where(s => s.LastArchiveKeyId == 0).ToList();

            if (unstarted.Count > 0)
            {
                var start = await new GetGraphBuildStartQuery(dbContext)
                    .ExecuteAsync(DateTime.UtcNow.AddDays(-retentionDays), token).ConfigureAwait(false);

                foreach (var state in unstarted.Where(_ => start > 0))
                {
                    state.LastArchiveKeyId = start;
                }
            }

            var groups = byGuid.Values.GroupBy(s => s.LastArchiveKeyId).OrderBy(g => g.Key).ToList();
            var batches = 0;
            long events = 0;

            foreach (var group in groups)
            {
                var groupDefinitions = definitions.Where(d => group.Any(s => s.GraphRegistryEdgeGuid == d.Guid))
                    .ToList();
                var watermark = group.Key;

                while (batches < maximumBatchesPerCycle)
                {
                    token.ThrowIfCancellationRequested();
                    await PlatformHoldGate.WaitWithinRunAsync("GraphBuildJob:Batch", token).ConfigureAwait(false);
                    var started = DateTime.UtcNow;
                    var window = await new GetGraphBuildWindowQuery(dbContext)
                        .ExecuteAsync(watermark, horizon, batchSize, token).ConfigureAwait(false);

                    if (window.Count == 0)
                    {
                        foreach (var state in group)
                        {
                            state.LastRunDate = DateTime.UtcNow;
                            await states.UpdateAsync(state, token).ConfigureAwait(false);
                        }

                        break;
                    }

                    var full = window.Count == batchSize;
                    var lastGuid = window[^1].EntityAnalysisModelInstanceEntryGuid;
                    var included = full
                        ? [.. window.Where(r => r.EntityAnalysisModelInstanceEntryGuid != lastGuid)]
                        : window;

                    if (included.Count == 0)
                    {
                        included = window;
                    }

                    var guids = included.Select(r => r.EntityAnalysisModelInstanceEntryGuid).Distinct().ToArray();
                    var pairs = await new GetGraphBuildPairsQuery(dbContext).ExecuteAsync(tenant,
                        [.. groupDefinitions.Select(d => d.Guid)], guids, token).ConfigureAwait(false);
                    var applied = await ApplyAsync(dbContext, tenant, groupDefinitions, pairs, token)
                        .ConfigureAwait(false);
                    watermark = included.Max(r => r.Id);
                    events += applied.Events;
                    batches++;

                    foreach (var state in group)
                    {
                        state.LastArchiveKeyId = watermark;
                        state.Events += applied.Events;
                        state.Edges += applied.Edges;
                        state.Nodes += applied.Nodes;
                        state.LastRunDate = DateTime.UtcNow;
                        state.LastBatchMilliseconds = (int)(DateTime.UtcNow - started).TotalMilliseconds;
                        state.StateId = 1;
                        state.Error = null;
                        await states.UpdateAsync(state, token).ConfigureAwait(false);
                    }

                    if (!full)
                    {
                        break;
                    }
                }
            }

            return (batches, events);
        }

        public async Task<(long Events, int Edges, int Nodes)> ApplyAsync(DbContext dbContext, int tenant,
            IReadOnlyList<GraphBuildDefinition> definitions, IReadOnlyList<GetGraphBuildPairsQueryDto> pairs,
            CancellationToken token = default)
        {
            if (pairs.Count == 0)
            {
                return (0, 0, 0);
            }

            var ownsTransaction = dbContext.Transaction == null;

            if (ownsTransaction)
            {
                await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);
            }

            try
            {
                await new AcquireTransactionAdvisoryLockQuery(dbContext)
                    .ExecuteAsync(AdvisoryLockNamespace, tenant, token).ConfigureAwait(false);

                var applied = await ApplyLockedAsync(dbContext, tenant, definitions, pairs, token)
                    .ConfigureAwait(false);

                if (ownsTransaction)
                {
                    await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);
                }

                return applied;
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

        private async Task<(long Events, int Edges, int Nodes)> ApplyLockedAsync(DbContext dbContext, int tenant,
            IReadOnlyList<GraphBuildDefinition> definitions, IReadOnlyList<GetGraphBuildPairsQueryDto> pairs,
            CancellationToken token)
        {
            var rows = pairs.Where(p => !string.IsNullOrEmpty(p.FromValue) && !string.IsNullOrEmpty(p.ToValue)
                                                                           && !(p.FromKey == p.ToKey &&
                                                                               p.FromValue == p.ToValue))
                .GroupBy(p => (p.Definition, p.ArchiveId, p.FromValue, p.ToValue))
                .Select(g => g.First())
                .ToList();

            foreach (var row in rows)
            {
                row.OccurredDate = Milliseconds(row.OccurredDate);
            }

            if (rows.Count > 0)
            {
                var existing = (await new GraphEdgeEventRepository(dbContext)
                        .GetByEntryGuidsAsync([.. rows.Select(r => r.EntityAnalysisModelInstanceEntryGuid).Distinct()],
                            token).ConfigureAwait(false))
                    .Where(e => e.Retracted == 0)
                    .ToList();
                var definitionByEdge = existing.Count == 0
                    ? []
                    : (await new GraphEdgeRepository(dbContext, tenant)
                        .GetByIdsAsync([.. existing.Select(e => e.GraphEdgeId).Distinct()], token)
                        .ConfigureAwait(false))
                    .ToDictionary(e => e.Id, e => e.GraphRegistryEdgeGuid);
                var applied = existing.Where(e => definitionByEdge.ContainsKey(e.GraphEdgeId))
                    .Select(e => (definitionByEdge[e.GraphEdgeId], e.EntityAnalysisModelInstanceEntryGuid,
                        e.ArchiveKeyVersion ?? 1))
                    .ToHashSet();
                rows =
                [
                    .. rows.Where(r => !applied.Contains((r.Definition, r.EntityAnalysisModelInstanceEntryGuid,
                        r.KeyVersion ?? 1)))
                ];
            }

            if (rows.Count == 0)
            {
                return (0, 0, 0);
            }

            var definitionsByGuid = definitions.ToDictionary(d => d.Guid);
            var touches = rows.SelectMany(r => new[]
                {
                    (r.FromKey, r.FromValue, r.OccurredDate), (r.ToKey, r.ToValue, r.OccurredDate)
                })
                .GroupBy(t => (t.Item1, t.Item2))
                .Select(g => new GraphNodeTouch(g.Key.Item1, g.Key.Item2, g.Min(t => t.OccurredDate),
                    g.Max(t => t.OccurredDate)))
                .ToList();
            var nodeIds = await new UpsertGraphNodesQuery(dbContext, tenant).ExecuteAsync(touches, token)
                .ConfigureAwait(false);
            var deltas = new List<GraphEdgeDelta>();
            var eventsByEdge = new Dictionary<(Guid, long, long), List<GetGraphBuildPairsQueryDto>>();

            foreach (var group in rows.GroupBy(r => (r.Definition, From: nodeIds[(r.FromKey, r.FromValue)],
                         To: nodeIds[(r.ToKey, r.ToValue)])))
            {
                var definition = definitionsByGuid[group.Key.Definition];
                var ordered = group.OrderBy(r => r.OccurredDate).ToList();
                var at = ordered[^1].OccurredDate;
                var folded = EdgeWeight.Fold(
                    ordered.Select(r => (new DateTimeOffset(DateTime.SpecifyKind(r.OccurredDate, DateTimeKind.Utc)),
                        definition.KindId == 2 ? r.Amount ?? 0 : 0)),
                    definition.HalfLifeDays, referenceAmount,
                    new DateTimeOffset(DateTime.SpecifyKind(at, DateTimeKind.Utc)));
                deltas.Add(new GraphEdgeDelta(definition.Guid, definition.KindId, definition.Restricted, group.Key.From,
                    group.Key.To, ordered.Count, definition.KindId == 2 ? ordered.Sum(r => r.Amount ?? 0) : 0,
                    ordered[0].OccurredDate, at, folded.DecayedCount, folded.DecayedAmount, at,
                    definition.HalfLifeDays, definition.KindPrior));
                eventsByEdge[group.Key] = ordered;
            }

            var edgeIds = await new UpsertGraphEdgesQuery(dbContext, tenant).ExecuteAsync(deltas, token)
                .ConfigureAwait(false);
            var events = new List<GraphEdgeEvent>();

            foreach (var (key, list) in eventsByEdge)
            {
                var edgeId = edgeIds[key];
                var kind = definitionsByGuid[key.Item1].KindId;

                events.AddRange(list.Select(r => new GraphEdgeEvent
                {
                    TenantRegistryId = tenant,
                    GraphEdgeId = edgeId,
                    ArchiveId = r.ArchiveId,
                    EntityAnalysisModelInstanceEntryGuid = r.EntityAnalysisModelInstanceEntryGuid,
                    ArchiveKeyVersion = r.KeyVersion ?? 1,
                    OccurredDate = r.OccurredDate,
                    Amount = kind == 2 ? r.Amount : null,
                    Retracted = 0
                }));
            }

            await new GraphEdgeEventRepository(dbContext).BulkCopyAsync(events, token).ConfigureAwait(false);

            return (events.Count, deltas.Count, touches.Count);
        }

        public async Task<int> ReprocessTenantAsync(DbContext dbContext, int tenant,
            IReadOnlyList<GraphBuildDefinition> definitions, CancellationToken token = default)
        {
            var entries = await new GetGraphReprocessedEntriesQuery(dbContext)
                .ExecuteAsync(tenant, ReprocessLimit, token)
                .ConfigureAwait(false);

            if (entries.Count == 0)
            {
                return 0;
            }

            var guids = entries.Select(e => e.EntityAnalysisModelInstanceEntryGuid).ToArray();
            var eventRepository = new GraphEdgeEventRepository(dbContext);
            var edgeRepository = new GraphEdgeRepository(dbContext, tenant);
            var stale = await eventRepository.GetByEntryGuidsAsync(guids, token).ConfigureAwait(false);
            await eventRepository.RetractAsync([.. stale.Select(e => e.Id)], token).ConfigureAwait(false);
            var definitionsByGuid = definitions.ToDictionary(d => d.Guid);

            foreach (var edgeId in stale.Select(e => e.GraphEdgeId).Distinct())
            {
                var edge = await edgeRepository.GetByIdAsync(edgeId, token).ConfigureAwait(false);

                if (edge == null || !definitionsByGuid.TryGetValue(edge.GraphRegistryEdgeGuid, out var definition))
                {
                    continue;
                }

                var remaining = await eventRepository.GetByEdgeAsync(edgeId, RecomputeEventLimit, token)
                    .ConfigureAwait(false);
                var at = remaining.Count == 0 ? edge.DecayedAt : remaining.Max(e => e.OccurredDate);
                var folded = EdgeWeight.Fold(
                    remaining.Select(e => (new DateTimeOffset(DateTime.SpecifyKind(e.OccurredDate, DateTimeKind.Utc)),
                        e.Amount ?? 0)),
                    definition.HalfLifeDays, referenceAmount,
                    new DateTimeOffset(DateTime.SpecifyKind(at, DateTimeKind.Utc)));
                await edgeRepository.ApplyRetractionAsync(edgeId, remaining.Count, remaining.Sum(e => e.Amount ?? 0),
                    folded.DecayedCount, folded.DecayedAmount, at, definition.KindPrior, token).ConfigureAwait(false);
            }

            var pairs = await new GetGraphBuildPairsQuery(dbContext).ExecuteAsync(tenant,
                [.. definitions.Select(d => d.Guid)], guids, token).ConfigureAwait(false);
            await ApplyAsync(dbContext, tenant, definitions, pairs, token).ConfigureAwait(false);

            return entries.Count;
        }

        public static DateTime Milliseconds(DateTime value)
        {
            return new DateTime(value.Ticks - value.Ticks % TimeSpan.TicksPerMillisecond, value.Kind);
        }

        public static async Task<bool> IndexIsValidAsync(DbContext dbContext, CancellationToken token)
        {
            var validity = new GetIndexValidByNameQuery(dbContext);

            return await validity.ExecuteAsync(ArchiveKeyIndexName, token).ConfigureAwait(false)
                   || await validity.ExecuteAsync(ArchiveKeyIndexName + ArchiveKeyStatisticsService.LiveRowsIndexSuffix,
                       token).ConfigureAwait(false);
        }
    }
}