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

using ArchiveKeyReindexRow = Jube.Data.Poco.ArchiveKeyReindex;
using Jube.Data.Context;
using Jube.Data.Query.GetArchiveKeyDeclarationsQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Engine.Integrity;
using Jube.Engine.Integrity.Models;
using Jube.Service.Query.ArchiveKeyReindex.Models;
using log4net;
using Newtonsoft.Json;

namespace Jube.Service.Query.ArchiveKeyReindex
{
    public sealed class ArchiveKeyReindexReconciler(ConnectionStringSource connectionString, ILog log)
    {
        public const string RequestedUser = "ArchiveKeyReindex";

        private string? fingerprint;

        public async Task<ArchiveKeyReindexReconcileSummary> ReconcileAsync(DateTime now, int settleSeconds,
            CancellationToken token = default)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            var nodes = (await new EntityAnalysisModelSynchronisationNodeStatusEntryRepository(dbContext)
                    .GetLiveWithTenantAndInstanceAsync(now, token).ConfigureAwait(false))
                .Select(s => (TenantRegistryId: s.TenantRegistryId!.Value, Instance: s.Instance!)).ToList();

            var snapshots = await new GetArchiveKeyDeclarationsQuery(dbContext).ExecuteAsync(now, token)
                .ConfigureAwait(false);

            var print = string.Join(';',
                nodes.Select(s => $"n{s.TenantRegistryId}|{s.Instance}").OrderBy(o => o, StringComparer.Ordinal)
                    .Concat(snapshots.Select(s =>
                            $"s{s.TenantRegistryId}|{s.EntityAnalysisModelId}|{s.Instance}|{s.Json?.GetHashCode()}")
                        .OrderBy(o => o, StringComparer.Ordinal)));

            if (print == fingerprint)
            {
                return new ArchiveKeyReindexReconcileSummary(true, 0, 0, 0, 0);
            }

            var liveByTenant = nodes.GroupBy(g => g.TenantRegistryId)
                .ToDictionary(g => g.Key, g => g.Select(s => s.Instance).ToHashSet(StringComparer.Ordinal));

            var states = snapshots.Select(Parse).Where(w => w != null).Select(s => s!).ToList();
            var modelIds = states.Select(s => s.EntityAnalysisModelId).Distinct().ToArray();
            var repository = new ArchiveKeyReindexRepository(dbContext);
            var existing = await repository.GetByEntityAnalysisModelIdsAsync(modelIds, token).ConfigureAwait(false);

            var inserted = 0;
            var promoted = 0;
            var requeued = 0;
            var retired = 0;
            var skipped = false;

            foreach (var model in states.GroupBy(g => g.EntityAnalysisModelId))
            {
                var tenant = model.First().TenantRegistryId;

                if (!liveByTenant.TryGetValue(tenant, out var liveInstances)
                    || model.All(a => a.ArchiveKeys is null))
                {
                    continue;
                }

                var declarations = model
                    .SelectMany(state => (state.ArchiveKeys ?? [])
                        .Select(key => (state.Instance, state.CapturedDate, Key: key)))
                    .GroupBy(g => (g.Key.SourceKindId, g.Key.SourceGuid))
                    .ToList();

                var rows = existing.Where(w => w.EntityAnalysisModelId == model.Key).ToList();

                foreach (var declaration in declarations)
                {
                    var latest = declaration.OrderByDescending(o => o.CapturedDate).First().Key;

                    var agreed = liveInstances.All(instance => declaration.Any(a =>
                        a.Instance == instance && Same(a.Key, latest)));

                    var row = rows.FirstOrDefault(f => f.SourceKindId == declaration.Key.SourceKindId
                                                       && f.SourceGuid == declaration.Key.SourceGuid);

                    var eligibleDate = now.AddSeconds(settleSeconds);

                    if (row is null)
                    {
                        var created = new ArchiveKeyReindexRow
                        {
                            Guid = Guid.NewGuid(),
                            TenantRegistryId = tenant,
                            EntityAnalysisModelId = model.Key,
                            SourceKindId = (short)declaration.Key.SourceKindId,
                            SourceGuid = declaration.Key.SourceGuid
                        };

                        ArchiveKeyReindexRequeue.ApplyDefinition(created, latest);
                        ArchiveKeyReindexRequeue.Apply(created,
                            agreed ? ArchiveKeyReindexStatus.Pending : ArchiveKeyReindexStatus.AwaitingSynchronisation,
                            ArchiveKeyReindexRequestKind.FlagApproved, RequestedUser, now,
                            agreed ? eligibleDate : null);

                        if (await TryInsertAsync(repository, created, token).ConfigureAwait(false))
                        {
                            inserted++;
                        }

                        continue;
                    }

                    var status = (ArchiveKeyReindexStatus)row.StatusId;
                    var readClaim = row.ClaimedBy;
                    var differs = !ArchiveKeyReindexRequeue.SameDefinition(row, latest);

                    // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault
                    switch (status)
                    {
                        case ArchiveKeyReindexStatus.Retired:
                            ArchiveKeyReindexRequeue.ApplyDefinition(row, latest);
                            ArchiveKeyReindexRequeue.Apply(row,
                                agreed
                                    ? ArchiveKeyReindexStatus.Pending
                                    : ArchiveKeyReindexStatus.AwaitingSynchronisation,
                                ArchiveKeyReindexRequestKind.FlagApproved, RequestedUser, now,
                                agreed ? eligibleDate : null);

                            if (await repository.UpdateGuardedAsync(row, (short)status, readClaim, token)
                                    .ConfigureAwait(false) == 0)
                            {
                                skipped = true;
                            }
                            else
                            {
                                inserted++;
                            }

                            continue;
                        case ArchiveKeyReindexStatus.AwaitingSynchronisation:
                            if (differs)
                            {
                                ArchiveKeyReindexRequeue.ApplyDefinition(row, latest);
                            }

                            if (agreed)
                            {
                                row.StatusId = (short)ArchiveKeyReindexStatus.Pending;
                                row.EligibleDate = eligibleDate;
                            }

                            if (differs || agreed)
                            {
                                if (await repository.UpdateGuardedAsync(row, (short)status, readClaim, token)
                                        .ConfigureAwait(false) == 0)
                                {
                                    skipped = true;
                                }
                                else if (agreed)
                                {
                                    promoted++;
                                }
                            }

                            continue;
                    }

                    if (!differs || !agreed)
                    {
                        continue;
                    }

                    if (status == ArchiveKeyReindexStatus.Running && readClaim != null)
                    {
                        skipped = true;

                        continue;
                    }

                    ArchiveKeyReindexRequeue.ApplyDefinition(row, latest);
                    ArchiveKeyReindexRequeue.Apply(row, ArchiveKeyReindexStatus.Pending,
                        ArchiveKeyReindexRequestKind.DefinitionChanged, RequestedUser, now, eligibleDate);

                    if (await repository.UpdateGuardedAsync(row, (short)status, readClaim, token)
                            .ConfigureAwait(false) == 0)
                    {
                        skipped = true;
                    }
                    else
                    {
                        requeued++;
                    }
                }

                foreach (var row in rows.Where(w => w.StatusId != (short)ArchiveKeyReindexStatus.Retired
                                                    && declarations.All(a => a.Key.SourceKindId != w.SourceKindId
                                                                             || a.Key.SourceGuid != w.SourceGuid)))
                {
                    var readStatus = row.StatusId;
                    var readClaim = row.ClaimedBy;

                    if (readStatus == (short)ArchiveKeyReindexStatus.Running && readClaim != null)
                    {
                        skipped = true;

                        continue;
                    }

                    row.StatusId = (short)ArchiveKeyReindexStatus.Retired;
                    row.ClaimedBy = null;
                    row.HeartbeatDate = null;

                    if (await repository.UpdateGuardedAsync(row, readStatus, readClaim, token)
                            .ConfigureAwait(false) == 0)
                    {
                        skipped = true;
                    }
                    else
                    {
                        retired++;
                    }
                }
            }

            if (!skipped)
            {
                fingerprint = print;
            }

            if (log.IsInfoEnabled && inserted + promoted + requeued + retired > 0)
            {
                log.Info(
                    $"ArchiveKeyReindexReconciler: {inserted} queued, {promoted} synchronised, {requeued} redefined and {retired} retired.");
            }

            return new ArchiveKeyReindexReconcileSummary(false, inserted, promoted, requeued, retired);
        }

        private EngineModelState? Parse(GetArchiveKeyDeclarationsQueryDto snapshot)
        {
            try
            {
                var state = JsonConvert.DeserializeObject<EngineModelState>(snapshot.Json);

                return state is null
                    ? null
                    : state with
                    {
                        TenantRegistryId = snapshot.TenantRegistryId,
                        EntityAnalysisModelId = snapshot.EntityAnalysisModelId,
                        Instance = snapshot.Instance
                    };
            }
            catch (JsonException ex)
            {
                log.Warn(
                    $"ArchiveKeyReindexReconciler: the engine snapshot of model {snapshot.EntityAnalysisModelId} on {snapshot.Instance} could not be read and is ignored.",
                    ex);

                return null;
            }
        }

        private static bool Same(EngineArchiveKey left, EngineArchiveKey right)
        {
            return left.Key == right.Key
                   && left.ProcessingTypeId == right.ProcessingTypeId
                   && left.ValueColumnId == right.ValueColumnId
                   && left.DataTypeId == right.DataTypeId
                   && left.ExtractionId == right.ExtractionId
                   && left.JsonPath.SequenceEqual(right.JsonPath);
        }

        private static async Task<bool> TryInsertAsync(ArchiveKeyReindexRepository repository,
            ArchiveKeyReindexRow row, CancellationToken token)
        {
            try
            {
                await repository.InsertAsync(row, token).ConfigureAwait(false);

                return true;
            }
            catch (Exception ex) when (ArchiveKeyReindexErrorCodes.Of(ex) ==
                                       ArchiveKeyReindexErrorCodes.UniqueViolation)
            {
                return false;
            }
        }
    }
}