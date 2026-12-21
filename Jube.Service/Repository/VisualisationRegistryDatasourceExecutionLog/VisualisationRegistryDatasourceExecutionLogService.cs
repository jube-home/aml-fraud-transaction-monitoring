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
using Jube.Dto.Repository.VisualisationRegistryDatasourceExecutionLog;
using Jube.Dto.Payload;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.VisualisationRegistryDatasourceExecutionLog;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.VisualisationRegistryDatasourceExecutionLog
{
    public sealed class VisualisationRegistryDatasourceExecutionLogService
    {
        private const int MaxListTake = 100000;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly VisualisationRegistryDatasourceExecutionLogRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private VisualisationRegistryDatasourceExecutionLogService(DbContext dbContext, string userName,
            int tenantRegistryId,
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
            repository = new VisualisationRegistryDatasourceExecutionLogRepository(dbContext);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;
        public static bool RequiresLandlord => true;

        public static Task<VisualisationRegistryDatasourceExecutionLogService> CreateAsync(DbContext dbContext,
            string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<VisualisationRegistryDatasourceExecutionLogService> CreateAsync(DbContext dbContext,
            string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(VisualisationRegistryDatasourceExecutionLogResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("VisualisationRegistryDatasourceExecutionLog.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(
                    strings[VisualisationRegistryDatasourceExecutionLogResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"VisualisationRegistryDatasourceExecutionLog.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(
                    strings[VisualisationRegistryDatasourceExecutionLogResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new VisualisationRegistryDatasourceExecutionLogService(dbContext, userName,
                resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists dashboard datasource executions -- one row per execution of a dashboard datasource or card "
                     + "query -- most recent first, with the datasource, the dashboard, the user, the outcome (Succeeded, "
                     + "Failed or Timed out), the number of records returned, how long it took in milliseconds and, for a "
                     + "failure, an error category (Timeout, RowLimit or Failed, never the error text). The parameter values a user "
                     + "supplied are never shown. Not scoped to any tenant, capped at 'take' rows (max 100000, default "
                     + "100000). Each of from/to defaults independently to the last hour when omitted. Optionally restrict "
                     + "to a date range (by CreatedDate) and a case-insensitive search. The response also carries the true "
                     + "Total row count (ignoring 'take') and summary Statistics for this DTO's continuous measured columns "
                     + "over the full filtered set.")]
        [ServiceOperation("VisualisationRegistryDatasourceExecutionLogList", OperationKind.Read, Idempotent = true)]
        public async Task<PayloadResult<VisualisationRegistryDatasourceExecutionLogDto>> ListAsync(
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
                "Case-insensitive contains match against the datasource name, the dashboard name or the user; null or empty matches every row.")]
            string? search = null,
            [Description(
                "Percentage (0-100) chance of including each row that already matches every other filter, evaluated independently per row. Omit for the normal most-recent-first behaviour.")]
            double? samplePercentage = null,
            [Description(
                "Column to sort by (e.g. 'createdDate', 'responseTime', 'records', 'outcome'); omitted sorts most-recent-first, and a name that is not a column of the list is refused.")]
            string? sortField = null,
            [Description(
                "'asc' for ascending or 'desc' for descending; omitted sorts descending, and anything else is refused.")]
            string? sortDirection = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasourceExecutionLog", "List", userName,
                tenantRegistryId, auditLog,
                log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            var clampedSamplePercentage = samplePercentage.HasValue
                ? Math.Clamp(samplePercentage.Value, 0.0, 100.0)
                : (double?)null;

            from ??= DateTime.UtcNow.AddHours(-1);
            to ??= DateTime.UtcNow;

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"VisualisationRegistryDatasourceExecutionLog.List: entry take={clampedTake} user={userName}");
            }

            try
            {
                EnsurePermitted("VisualisationRegistryDatasourceExecutionLog.List");

                var rows = await repository.GetLastAsync(clampedTake, from, to, search,
                    clampedSamplePercentage, sortField, sortDirection, token).ConfigureAwait(false);

                var dtos = rows.Select(r => new VisualisationRegistryDatasourceExecutionLogDto(r.Id,
                    r.CreatedDate.GetValueOrDefault(), r.DatasourceName, r.DashboardName, r.CreatedUser,
                    Outcome(r.Outcome), r.Records.GetValueOrDefault(), r.ResponseTime.GetValueOrDefault(),
                    ErrorCategory(r.Error))).ToList();

                var total = await repository.CountAsync(from, to, search, clampedSamplePercentage, token)
                    .ConfigureAwait(false);

                var statistics = await repository
                    .GetStatisticsAsync(from, to, search, clampedSamplePercentage, MaxListTake, token)
                    .ConfigureAwait(false);

                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"VisualisationRegistryDatasourceExecutionLog.List: {dtos.Count} rows user={userName}");
                }

                return new PayloadResult<VisualisationRegistryDatasourceExecutionLogDto>(dtos, total, statistics);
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
                    log.Debug($"VisualisationRegistryDatasourceExecutionLog.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"VisualisationRegistryDatasourceExecutionLog.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        internal static string? ErrorCategory(string? stored)
        {
            if (string.IsNullOrEmpty(stored))
            {
                return stored;
            }

            if (stored.Contains("timeout", StringComparison.OrdinalIgnoreCase) ||
                stored.Contains("timed out", StringComparison.OrdinalIgnoreCase))
            {
                return "Timeout";
            }

            return stored.Contains("larger than the limit", StringComparison.OrdinalIgnoreCase) ? "RowLimit" : "Failed";
        }

        private static string Outcome(int outcome)
        {
            return outcome switch
            {
                0 => "Succeeded",
                2 => "Timed out",
                _ => "Failed"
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

            throw new ForbiddenException(strings[VisualisationRegistryDatasourceExecutionLogResources.PermissionDenied],
                permissions);
        }
    }
}