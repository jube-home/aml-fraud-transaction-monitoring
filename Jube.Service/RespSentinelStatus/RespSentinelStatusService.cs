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
using Jube.Dto.Payload;
using Jube.Dto.RespSentinelStatus;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.RespSentinelStatus;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.RespSentinelStatus
{
    public sealed class RespSentinelStatusService
    {
        private const int MaxListTake = 100000;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly RespSentinelStatusRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private RespSentinelStatusService(DbContext dbContext, string userName, int tenantRegistryId,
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
            repository = new RespSentinelStatusRepository(dbContext);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;
        public static bool RequiresLandlord => true;

        public static Task<RespSentinelStatusService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<RespSentinelStatusService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(RespSentinelStatusResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("RespSentinelStatus.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[RespSentinelStatusResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"RespSentinelStatus.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[RespSentinelStatusResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new RespSentinelStatusService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists per-minute RESP Sentinel topology snapshots -- one row per master/slave/sentinel " +
                     "entity Sentinel reports, most recent first when no sort is given, capped at 'take' " +
                     "rows (max 100000, default 100000). Each of from/to defaults independently to the last " +
                     "hour when omitted. Not scoped to any Model or tenant. Only populated when Sentinel is " +
                     "actually in use. Slave rows carry ReplicationLagSeconds -- seconds since that replica's " +
                     "last ACK, read from the actual master's own INFO reply since Sentinel itself reports " +
                     "no lag/time figure. Optionally restrict to a date range (by OccurredDate), an exact " +
                     "entityTypeId match, and/or a case-insensitive substring search against Name, Ip, Flags " +
                     "or MasterLinkStatus -- search Flags for 's_down'/'o_down'/'failover_in_progress' to " +
                     "spot an ongoing problem. Optionally apply samplePercentage on top of every other " +
                     "filter to draw a random subset instead of the most recent rows -- useful for taking an " +
                     "unbiased baseline sample of activity to compare later, rather than only ever seeing " +
                     "the latest, potentially unrepresentative rows. The response also carries the true " +
                     "Total row count (ignoring 'take') and summary Statistics for this DTO's continuous " +
                     "measured columns (ReplicationLagSeconds, NumSlaves, NumOtherSentinels, Quorum, " +
                     "DownAfterMilliseconds) over the full filtered set -- Port, MasterPort and " +
                     "SlaveReplOffset are excluded despite being numeric, since they identify a network port " +
                     "or replication-log position rather than measure a quantity.")]
        [ServiceOperation("RespSentinelStatusList", OperationKind.Read, Idempotent = true)]
        public async Task<PayloadResult<RespSentinelStatusDto>> ListAsync(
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
                "Exact match against EntityTypeId (1=Master, 2=Slave, 3=Sentinel); null matches every row.")]
            int? entityTypeId = null,
            [Description(
                "Case-insensitive substring match against Name, Ip, Flags or MasterLinkStatus; null or empty matches every row.")]
            string? search = null,
            [Description(
                "Percentage (0-100) chance of including each row that already matches every other filter, evaluated independently per row -- e.g. 10 returns roughly a random one-tenth of matching rows, not the newest tenth. Omit for the normal most-recent-first behaviour. Not surfaced in any admin UI; intended for an agent building an unbiased baseline sample of activity to compare against later, rather than for browsing.")]
            double? samplePercentage = null,
            [Description(
                "Column to sort by (e.g. 'occurredDate', 'replicationLagSeconds', 'numSlaves'); omitted sorts most-recent-first, and a name that is not a column of the list is refused.")]
            string? sortField = null,
            [Description(
                "'asc' for ascending or 'desc' for descending; omitted sorts descending, and anything else is refused.")]
            string? sortDirection = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("RespSentinelStatus", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            var clampedSamplePercentage = samplePercentage.HasValue
                ? Math.Clamp(samplePercentage.Value, 0.0, 100.0)
                : (double?)null;

            from ??= DateTime.UtcNow.AddHours(-1);
            to ??= DateTime.UtcNow;

            if (log.IsDebugEnabled)
            {
                log.Debug($"RespSentinelStatus.List: entry take={clampedTake} user={userName}");
            }

            try
            {
                EnsurePermitted("RespSentinelStatus.List");

                var rows = await repository.GetLastAsync(clampedTake, from, to, entityTypeId, search,
                    clampedSamplePercentage, sortField, sortDirection, token).ConfigureAwait(false);

                var dtos = rows.Select(r => new RespSentinelStatusDto(
                    r.Id, r.OccurredDate.GetValueOrDefault(), r.EntityTypeId.GetValueOrDefault(),
                    DescribeEntityType((RespSentinelEntityType)r.EntityTypeId.GetValueOrDefault()), r.Name, r.Ip,
                    r.Port.GetValueOrDefault(), r.Flags, r.MasterLinkStatus, r.MasterHost, r.MasterPort,
                    r.SlaveReplOffset, r.ReplicationLagSeconds, r.NumSlaves, r.NumOtherSentinels, r.Quorum,
                    r.DownAfterMilliseconds, r.RunId, r.CreatedDate.GetValueOrDefault(), r.Instance)).ToList();

                var total = await repository.CountAsync(from, to, entityTypeId, search, clampedSamplePercentage,
                    token).ConfigureAwait(false);

                var statistics = await repository
                    .GetStatisticsAsync(from, to, entityTypeId, search, clampedSamplePercentage, MaxListTake,
                        token)
                    .ConfigureAwait(false);

                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"RespSentinelStatus.List: {dtos.Count} rows user={userName}");
                }

                return new PayloadResult<RespSentinelStatusDto>(dtos, total, statistics);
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
                    log.Debug($"RespSentinelStatus.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"RespSentinelStatus.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private static string DescribeEntityType(RespSentinelEntityType entityType)
        {
            return entityType switch
            {
                RespSentinelEntityType.Master => "Master",
                RespSentinelEntityType.Slave => "Slave",
                RespSentinelEntityType.Sentinel => "Sentinel",
                _ => "Unknown"
            };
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

            throw new ForbiddenException(strings[RespSentinelStatusResources.PermissionDenied], permissions);
        }
    }
}