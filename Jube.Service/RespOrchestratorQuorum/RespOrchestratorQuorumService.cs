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

using System.ComponentModel;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.RespOrchestratorQuorum;
using Jube.Dto.Payload;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.RespOrchestratorQuorum;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.RespOrchestratorQuorum
{
    public sealed class RespOrchestratorQuorumService
    {
        private const int MaxListTake = 100000;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly RespOrchestratorQuorumRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private RespOrchestratorQuorumService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            repository = new RespOrchestratorQuorumRepository(dbContext);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;
        public static bool RequiresLandlord => true;

        public static Task<RespOrchestratorQuorumService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<RespOrchestratorQuorumService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(RespOrchestratorQuorumResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("RespOrchestratorQuorum.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[RespOrchestratorQuorumResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"RespOrchestratorQuorum.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[RespOrchestratorQuorumResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new RespOrchestratorQuorumService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description(
            "Lists RESP orchestrator quorum samples: what each instance could see of every party to a failover " +
            "of the RESP store, which is etcd, the observers, the replicas of the primary and the redundancy " +
            "of the store. One row per instance per sample interval and one at once when a quorum state " +
            "changes, so rows of different instances for the same moment are expected and are not duplicates: " +
            "group by Instance. Most recent first when no sort is given, capped at 'take' rows (max 100000, " +
            "default 100000). Each of from/to defaults independently to the last hour when omitted. Not scoped " +
            "to any Model or tenant. Optionally filter by quorumStateId (3 shows lost quorum), redundancyId " +
            "(3 and 4 mean no failover is possible), modeId, a case-insensitive substring search, and " +
            "samplePercentage for an unbiased random subset. The response also carries the true Total row " +
            "count and summary Statistics for the counts and the largest replica lag.")]
        [ServiceOperation("RespOrchestratorQuorumList", OperationKind.Read, Idempotent = true)]
        public async Task<PayloadResult<RespOrchestratorQuorumDto>> ListAsync(
            [Description(
                "Maximum number of rows to return, most recent first when no sort is given; clamped to 100000.")]
            int take = 100000,
            [Description(
                "Only include rows with CreatedDate on or after this UTC timestamp; defaults to 1 hour before the current time when omitted.")]
            DateTime? from = null,
            [Description(
                "Only include rows with CreatedDate on or before this UTC timestamp; defaults to the current time when omitted.")]
            DateTime? to = null,
            [Description(
                "Exact match against ModeId (1=Act, 2=ObserveOnly, 3=Idle, 4=Refused); null matches every row.")]
            int? modeId = null,
            [Description(
                "Exact match against RedundancyId (1=Full, 2=Degraded, 3=None, 4=NoPrimary); null matches every row.")]
            int? redundancyId = null,
            [Description(
                "Exact match against QuorumStateId (1=Healthy, 2=Degraded, 3=Lost); null matches every row.")]
            int? quorumStateId = null,
            [Description(
                "Case-insensitive substring match against Instance, ClusterName, LeaderInstance or PrimaryEndpoint; null or empty matches every row.")]
            string? search = null,
            [Description(
                "Percentage (0-100) chance of including each row that already matches every other filter, evaluated independently per row -- e.g. 10 returns roughly a random one-tenth of matching rows, not the newest tenth. Omit for the normal most-recent-first behaviour. Not surfaced in any admin UI; intended for an agent building an unbiased baseline sample of activity to compare against later, rather than for browsing.")]
            double? samplePercentage = null,
            [Description(
                "Column to sort by (e.g. 'createdDate', 'instance'); omitted sorts most-recent-first, and a name that is not a column of the list is refused.")]
            string? sortField = null,
            [Description(
                "'asc' for ascending or 'desc' for descending; omitted sorts descending, and anything else is refused.")]
            string? sortDirection = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("RespOrchestratorQuorum", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            var clampedSamplePercentage = samplePercentage.HasValue
                ? Math.Clamp(samplePercentage.Value, 0.0, 100.0)
                : (double?)null;

            from ??= DateTime.UtcNow.AddHours(-1);
            to ??= DateTime.UtcNow;

            if (log.IsDebugEnabled)
            {
                log.Debug($"RespOrchestratorQuorum.List: entry take={clampedTake} user={userName}");
            }

            try
            {
                EnsurePermitted("RespOrchestratorQuorum.List");

                var rows = await repository.GetLastAsync(clampedTake, from, to, modeId, redundancyId, quorumStateId,
                    search,
                    clampedSamplePercentage, sortField, sortDirection, token).ConfigureAwait(false);

                var dtos = rows.Select(ToDto).ToList();

                var total = await repository.CountAsync(from, to, modeId, redundancyId, quorumStateId, search,
                    clampedSamplePercentage,
                    token).ConfigureAwait(false);

                var statistics = await repository
                    .GetStatisticsAsync(from, to, modeId, redundancyId, quorumStateId, search, clampedSamplePercentage,
                        MaxListTake, token)
                    .ConfigureAwait(false);

                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"RespOrchestratorQuorum.List: {dtos.Count} rows user={userName}");
                }

                return new PayloadResult<RespOrchestratorQuorumDto>(dtos, total, statistics);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"RespOrchestratorQuorum.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"RespOrchestratorQuorum.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private static RespOrchestratorQuorumDto ToDto(Data.Poco.RespOrchestratorQuorum row)
        {
            return new RespOrchestratorQuorumDto(row.Id, row.CreatedDate.GetValueOrDefault(), row.Instance,
                row.ClusterName, row.Enabled, row.TopologyKindId.GetValueOrDefault(),
                Describe<RespOrchestratorTopologyKind>(row.TopologyKindId.GetValueOrDefault()),
                row.ModeId.GetValueOrDefault(), Describe<RespOrchestratorMode>(row.ModeId.GetValueOrDefault()),
                row.IsLeader, LogTextRedactor.Redact(row.LeaderInstance), row.Term, row.EtcdReachable,
                row.EtcdMembersConfigured, row.EtcdMembersHealthy, row.EtcdQuorumMet, row.ObserverRoster,
                row.ObserversLive, row.ObserverQuorumRequired, row.ObserverQuorumBasisId.GetValueOrDefault(),
                Describe<RespOrchestratorQuorumBasis>(row.ObserverQuorumBasisId.GetValueOrDefault()),
                row.ObserverQuorumMet, row.ObserversReportingPrimaryUnreachable,
                LogTextRedactor.Redact(row.PrimaryEndpoint), row.PrimaryReachable, row.EvidenceId,
                DescribeOptional<RespOrchestratorEvidence>(row.EvidenceId), row.NodesConfigured,
                row.NodesReachable, row.ReplicasAttached, row.RedundancyId.GetValueOrDefault(),
                Describe<RespOrchestratorRedundancy>(row.RedundancyId.GetValueOrDefault()),
                row.MaximumReplicaLagBytes, LogTextRedactor.Redact(row.CandidateEndpoint),
                row.QuorumStateId.GetValueOrDefault(),
                Describe<RespOrchestratorQuorumState>(row.QuorumStateId.GetValueOrDefault()));
        }

        private static string Describe<TEnum>(int value) where TEnum : struct, Enum
        {
            var member = (TEnum)Enum.ToObject(typeof(TEnum), value);

            return Enum.IsDefined(member) ? member.ToString() : "Unknown";
        }

        private static string? DescribeOptional<TEnum>(int? value) where TEnum : struct, Enum
        {
            return value is null ? null : Describe<TEnum>(value.Value);
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Landlord)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied (landlord only) user={userName}");
            }

            throw new ForbiddenException(strings[RespOrchestratorQuorumResources.PermissionDenied], permissions);
        }
    }
}