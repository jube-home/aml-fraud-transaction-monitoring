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
using Jube.Dto.RespOrchestratorEvent;
using Jube.Dto.Payload;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.RespOrchestratorEvent;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.RespOrchestratorEvent
{
    public sealed class RespOrchestratorEventService
    {
        private const int MaxListTake = 100000;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly RespOrchestratorEventRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private RespOrchestratorEventService(DbContext dbContext, string userName, int tenantRegistryId,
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
            repository = new RespOrchestratorEventRepository(dbContext);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;
        public static bool RequiresLandlord => true;

        public static Task<RespOrchestratorEventService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<RespOrchestratorEventService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(RespOrchestratorEventResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("RespOrchestratorEvent.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[RespOrchestratorEventResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"RespOrchestratorEvent.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[RespOrchestratorEventResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new RespOrchestratorEventService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists RESP orchestrator events: leadership, formation, failover started, completed, timed out or " +
                     "withheld, replicas attached or lagging, quorum degraded, lost and restored. A failover event " +
                     "carries the evidence, whether quorum was degraded, the candidate and last primary offsets and " +
                     "the estimated loss in bytes. Most recent first when no sort is given, capped at 'take' rows (max " +
                     "100000, default 100000). Each of from/to defaults independently to the last hour when omitted. " +
                     "Not scoped to any Model or tenant. Optionally filter by eventTypeId, partyId, a " +
                     "case-insensitive substring search, and samplePercentage for an unbiased random subset. The " +
                     "response also carries the true Total row count and summary Statistics for the estimated loss.")]
        [ServiceOperation("RespOrchestratorEventList", OperationKind.Read, Idempotent = true)]
        public async Task<PayloadResult<RespOrchestratorEventDto>> ListAsync(
            [Description(
                "Maximum number of rows to return, most recent first when no sort is given; clamped to 100000.")]
            int take = 100000,
            [Description(
                "Only include rows with OccurredDate on or after this UTC timestamp; defaults to 1 hour before the current time when omitted.")]
            DateTime? from = null,
            [Description(
                "Only include rows with OccurredDate on or before this UTC timestamp; defaults to the current time when omitted.")]
            DateTime? to = null,
            [Description(
                "Exact match against EventTypeId (1=LeadershipAcquired, 2=LeadershipLost, 3=PrimaryAdopted, 4=TopologyFormed, 5=FailoverWithheld, 6=FailoverStarted, 7=FailoverCompleted, 8=FailoverTimedOut, 9=OwnershipRestored, 10=GenerationHardened, 11=NodeMet, 12=NodeForgotten, 13=ReplicaAttached, 14=ReplicaLagging, 15=StalePrimaryDemoted, 16=SplitOwnership, 17=StateForeign, 18=QuorumDegraded, 19=QuorumLost, 20=QuorumRestored, 21=RosterShrunk, 22=ExternalManagerDetected, 23=ActionNotConverging, 24=DisabledOnInstance, 25=PrimaryRoleLost); null matches every row.")]
            int? eventTypeId = null,
            [Description(
                "Exact match against PartyId (1=Etcd, 2=Observers, 3=StoreWitnesses, 4=Redundancy, 5=Leader); null matches every row.")]
            int? partyId = null,
            [Description(
                "Case-insensitive substring match against Instance, ClusterName, NodeEndpoint, NodeKey, PreviousValue, NewValue or Detail; null or empty matches every row.")]
            string? search = null,
            [Description(
                "Percentage (0-100) chance of including each row that already matches every other filter, evaluated independently per row -- e.g. 10 returns roughly a random one-tenth of matching rows, not the newest tenth. Omit for the normal most-recent-first behaviour. Not surfaced in any admin UI; intended for an agent building an unbiased baseline sample of activity to compare against later, rather than for browsing.")]
            double? samplePercentage = null,
            [Description(
                "Column to sort by (e.g. 'occurredDate', 'instance'); omitted sorts most-recent-first, and a name that is not a column of the list is refused.")]
            string? sortField = null,
            [Description("'asc' for ascending or 'desc' for descending; omitted sorts descending, and anything else is refused.")]
            string? sortDirection = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("RespOrchestratorEvent", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            var clampedSamplePercentage = samplePercentage.HasValue
                ? Math.Clamp(samplePercentage.Value, 0.0, 100.0)
                : (double?)null;

            from ??= DateTime.UtcNow.AddHours(-1);
            to ??= DateTime.UtcNow;

            if (log.IsDebugEnabled)
            {
                log.Debug($"RespOrchestratorEvent.List: entry take={clampedTake} user={userName}");
            }

            try
            {
                EnsurePermitted("RespOrchestratorEvent.List");

                var rows = await repository.GetLastAsync(clampedTake, from, to, eventTypeId, partyId, search,
                    clampedSamplePercentage, sortField, sortDirection, token).ConfigureAwait(false);

                var dtos = rows.Select(ToDto).ToList();

                var total = await repository.CountAsync(from, to, eventTypeId, partyId, search, clampedSamplePercentage,
                    token).ConfigureAwait(false);

                var statistics = await repository
                    .GetStatisticsAsync(from, to, eventTypeId, partyId, search, clampedSamplePercentage, MaxListTake, token)
                    .ConfigureAwait(false);

                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"RespOrchestratorEvent.List: {dtos.Count} rows user={userName}");
                }

                return new PayloadResult<RespOrchestratorEventDto>(dtos, total, statistics);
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
                    log.Debug($"RespOrchestratorEvent.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"RespOrchestratorEvent.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private static RespOrchestratorEventDto ToDto(Data.Poco.RespOrchestratorEvent row)
        {
            return new RespOrchestratorEventDto(row.Id, row.OccurredDate.GetValueOrDefault(), row.Instance,
                row.ClusterName, row.Term, row.EventTypeId.GetValueOrDefault(),
                Describe<RespOrchestratorEventType>(row.EventTypeId.GetValueOrDefault()),
                LogTextRedactor.Redact(row.NodeEndpoint), LogTextRedactor.Redact(row.NodeKey),
                LogTextRedactor.Redact(row.PreviousValue), LogTextRedactor.Redact(row.NewValue), row.ReasonId,
                DescribeOptional<RespOrchestratorWithheldReason>(row.ReasonId), row.PartyId,
                DescribeOptional<RespOrchestratorQuorumParty>(row.PartyId), row.EvidenceId,
                DescribeOptional<RespOrchestratorEvidence>(row.EvidenceId), row.DegradedQuorum,
                row.CandidateOffset, row.LastPrimaryOffset, row.EstimatedLossBytes,
                LogTextRedactor.Redact(row.Detail));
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

            throw new ForbiddenException(strings[RespOrchestratorEventResources.PermissionDenied], permissions);
        }
    }
}
