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
using Jube.Dto.RespOrchestratorStatus;
using Jube.Dto.Payload;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.RespOrchestratorStatus;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.RespOrchestratorStatus
{
    public sealed class RespOrchestratorStatusService
    {
        private const int MaxListTake = 100000;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly RespOrchestratorStatusRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private RespOrchestratorStatusService(DbContext dbContext, string userName, int tenantRegistryId,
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
            repository = new RespOrchestratorStatusRepository(dbContext);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;
        public static bool RequiresLandlord => true;

        public static Task<RespOrchestratorStatusService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<RespOrchestratorStatusService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(RespOrchestratorStatusResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("RespOrchestratorStatus.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[RespOrchestratorStatusResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"RespOrchestratorStatus.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[RespOrchestratorStatusResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new RespOrchestratorStatusService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists RESP orchestrator node status samples: one row per store node per sample interval as the " +
                     "leader instance saw it, with its role, reachability, generation, replication offset, lag behind " +
                     "the primary in bytes and primary link. Most recent first when no sort is given, capped at 'take' " +
                     "rows (max 100000, default 100000). Each of from/to defaults independently to the last hour when " +
                     "omitted. Not scoped to any Model or tenant. Optionally filter by roleId, a case-insensitive " +
                     "substring search, and samplePercentage for an unbiased random subset. The response also carries " +
                     "the true Total row count and summary Statistics for the lag.")]
        [ServiceOperation("RespOrchestratorStatusList", OperationKind.Read, Idempotent = true)]
        public async Task<PayloadResult<RespOrchestratorStatusDto>> ListAsync(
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
                "Exact match against RoleId (1=Primary, 2=Replica, 3=Unassigned, 4=Unreachable); null matches every row.")]
            int? roleId = null,
            [Description(
                "Case-insensitive substring match against Instance, ClusterName, NodeEndpoint or NodeKey; null or empty matches every row.")]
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
            using var op = OperationScope.Start("RespOrchestratorStatus", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            var clampedSamplePercentage = samplePercentage.HasValue
                ? Math.Clamp(samplePercentage.Value, 0.0, 100.0)
                : (double?)null;

            from ??= DateTime.UtcNow.AddHours(-1);
            to ??= DateTime.UtcNow;

            if (log.IsDebugEnabled)
            {
                log.Debug($"RespOrchestratorStatus.List: entry take={clampedTake} user={userName}");
            }

            try
            {
                EnsurePermitted("RespOrchestratorStatus.List");

                var rows = await repository.GetLastAsync(clampedTake, from, to, roleId, search,
                    clampedSamplePercentage, sortField, sortDirection, token).ConfigureAwait(false);

                var dtos = rows.Select(ToDto).ToList();

                var total = await repository.CountAsync(from, to, roleId, search, clampedSamplePercentage,
                    token).ConfigureAwait(false);

                var statistics = await repository
                    .GetStatisticsAsync(from, to, roleId, search, clampedSamplePercentage, MaxListTake, token)
                    .ConfigureAwait(false);

                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"RespOrchestratorStatus.List: {dtos.Count} rows user={userName}");
                }

                return new PayloadResult<RespOrchestratorStatusDto>(dtos, total, statistics);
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
                    log.Debug($"RespOrchestratorStatus.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"RespOrchestratorStatus.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private static RespOrchestratorStatusDto ToDto(Data.Poco.RespOrchestratorStatus row)
        {
            return new RespOrchestratorStatusDto(row.Id, row.CreatedDate.GetValueOrDefault(), row.Instance,
                row.ClusterName, row.Term, LogTextRedactor.Redact(row.NodeEndpoint),
                LogTextRedactor.Redact(row.NodeKey), row.RoleId.GetValueOrDefault(),
                Describe<RespOrchestratorNodeRole>(row.RoleId.GetValueOrDefault()), row.Reachable, row.Generation,
                row.ReplicationOffset, row.LagBytes, row.PrimaryLinkUp);
        }

        private static string Describe<TEnum>(int value) where TEnum : struct, Enum
        {
            var member = (TEnum)Enum.ToObject(typeof(TEnum), value);

            return Enum.IsDefined(member) ? member.ToString() : "Unknown";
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

            throw new ForbiddenException(strings[RespOrchestratorStatusResources.PermissionDenied], permissions);
        }
    }
}