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
using Jube.Dto.DynamicSqlPerformanceCounter;
using Jube.Dto.Payload;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.DynamicSqlPerformanceCounter;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.DynamicSqlPerformanceCounter
{
    public sealed class DynamicSqlPerformanceCounterService
    {
        private const int MaxListTake = 100000;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly DynamicSqlPerformanceCounterRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private DynamicSqlPerformanceCounterService(DbContext dbContext, string userName, int tenantRegistryId,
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
            repository = new DynamicSqlPerformanceCounterRepository(dbContext);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;
        public static bool RequiresLandlord => true;

        public static Task<DynamicSqlPerformanceCounterService> CreateAsync(DbContext dbContext, string? userName,
            ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<DynamicSqlPerformanceCounterService> CreateAsync(DbContext dbContext,
            string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(DynamicSqlPerformanceCounterResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("DynamicSqlPerformanceCounter.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[DynamicSqlPerformanceCounterResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"DynamicSqlPerformanceCounter.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[DynamicSqlPerformanceCounterResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new DynamicSqlPerformanceCounterService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description(
            "Lists per-minute dynamic SQL performance rows -- one row per consumer per node per minute, written only when the " +
            "consumer ran at least one statement through the guarded read only executor -- most recent first when no sort is " +
            "given, capped at 'take' rows (max 100000, default 100000). Each row carries Executions, Failures, Timeouts " +
            "(SQLSTATE 57014 or client timeout), Cancellations, RowLimitHits (results truncated or rejected by a row cap), " +
            "Rows and Total/MaximumMilliseconds for that minute. It never holds SQL text or parameter values. Answers which " +
            "caller (Ask Jooby, dashboards, case forms and checklists, seeded case queries and so on) is slow, failing or " +
            "timing out. Each of from/to defaults independently to the last hour when omitted. Not scoped to any Model or " +
            "tenant. Optionally restrict to a date range (by CreatedDate), a case-insensitive search matching the consumer or the instance. The response also carries the true Total row count (ignoring 'take') and summary Statistics " +
            "for this DTO's continuous measured columns over the full filtered set.")]
        [ServiceOperation("DynamicSqlPerformanceCounterList", OperationKind.Read, Idempotent = true)]
        public async Task<PayloadResult<DynamicSqlPerformanceCounterDto>> ListAsync(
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
                "Case-insensitive contains match against the consumer name or the hostname of the node that wrote the row; null or empty matches every row.")]
            string? search = null,
            [Description(
                "Percentage (0-100) chance of including each row that already matches every other filter, evaluated independently per row. Omit for the normal most-recent-first behaviour.")]
            double? samplePercentage = null,
            [Description(
                "Column to sort by (e.g. 'createdDate', 'executions', 'consumer'); omitted sorts most-recent-first, and a name that is not a column of the list is refused.")]
            string? sortField = null,
            [Description(
                "'asc' for ascending or 'desc' for descending; omitted sorts descending, and anything else is refused.")]
            string? sortDirection = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("DynamicSqlPerformanceCounter", "List", userName, tenantRegistryId,
                auditLog,
                log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            var clampedSamplePercentage = samplePercentage.HasValue
                ? Math.Clamp(samplePercentage.Value, 0.0, 100.0)
                : (double?)null;

            from ??= DateTime.UtcNow.AddHours(-1);
            to ??= DateTime.UtcNow;

            if (log.IsDebugEnabled)
            {
                log.Debug($"DynamicSqlPerformanceCounter.List: entry take={clampedTake} user={userName}");
            }

            try
            {
                EnsurePermitted("DynamicSqlPerformanceCounter.List");

                var rows = await repository.GetLastAsync(clampedTake, from, to, search,
                    clampedSamplePercentage, sortField, sortDirection, token).ConfigureAwait(false);

                var dtos = rows.Select(r => new DynamicSqlPerformanceCounterDto(r.Id, r.CreatedDate.GetValueOrDefault(),
                    r.Consumer, r.Instance, r.Executions.GetValueOrDefault(), r.Failures.GetValueOrDefault(),
                    r.Timeouts.GetValueOrDefault(), r.Cancellations.GetValueOrDefault(),
                    r.RowLimitHits.GetValueOrDefault(), r.Rows.GetValueOrDefault(),
                    r.TotalMilliseconds.GetValueOrDefault(), r.MaximumMilliseconds.GetValueOrDefault())).ToList();

                var total = await repository.CountAsync(from, to, search, clampedSamplePercentage, token)
                    .ConfigureAwait(false);

                var statistics = await repository
                    .GetStatisticsAsync(from, to, search, clampedSamplePercentage, MaxListTake, token)
                    .ConfigureAwait(false);

                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"DynamicSqlPerformanceCounter.List: {dtos.Count} rows user={userName}");
                }

                return new PayloadResult<DynamicSqlPerformanceCounterDto>(dtos, total, statistics);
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
                    log.Debug($"DynamicSqlPerformanceCounter.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"DynamicSqlPerformanceCounter.List: unexpected failure user={userName}", ex);
                throw;
            }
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

            throw new ForbiddenException(strings[DynamicSqlPerformanceCounterResources.PermissionDenied], permissions);
        }
    }
}