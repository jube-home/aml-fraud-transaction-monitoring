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

using Jube.Dto.Options;
using System.ComponentModel;
using Jube.Data.Context;
using Jube.Data.Query.GetRespMessageQueuePerformanceCounterListQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.RespMessageQueuePerformanceCounter;
using Jube.Dto.Payload;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.RespMessageQueuePerformanceCounter;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.RespMessageQueuePerformanceCounter
{
    public sealed class RespMessageQueuePerformanceCounterService
    {
        private const int MaxListTake = 100000;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private RespMessageQueuePerformanceCounterService(DbContext dbContext, string userName,
            int tenantRegistryId, PermissionValidation permissionValidation, ILog log, ILog auditLog,
            IServiceChangeBus serviceChangeBus, IStringLocalizer strings)
        {
            this.log = log;
            this.auditLog = auditLog;
            this.dbContext = dbContext;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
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

            throw new ForbiddenException(strings[RespMessageQueuePerformanceCounterResources.PermissionDenied],
                permissions);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;
        public static bool RequiresLandlord => true;

        public static Task<RespMessageQueuePerformanceCounterService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<RespMessageQueuePerformanceCounterService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(RespMessageQueuePerformanceCounterResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("RespMessageQueuePerformanceCounter.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(
                    strings[RespMessageQueuePerformanceCounterResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"RespMessageQueuePerformanceCounter.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(
                    strings[RespMessageQueuePerformanceCounterResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new RespMessageQueuePerformanceCounterService(dbContext, userName,
                resolvedTenantRegistryId.Value, permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists message queue performance rows, most recent first when no sort is given, capped at " +
                     "'take' rows (max 100000, default 100000). Each row is one RESP message queue of one tenant and " +
                     "model as sampled by one node about once a minute: Depth (messages waiting in the whole queue) " +
                     "and what that node did since its last sample (Enqueued, Processed, Requeued, DeadLettered). Rows " +
                     "that would be all zero are not written. Each of from/to defaults independently to the last hour " +
                     "when omitted. Optionally restrict to a date range and/or an exact queueId. Landlord only: every " +
                     "other caller is refused with a 403 (permission denied). Optionally apply samplePercentage to " +
                     "draw a random subset instead of the most recent rows. The response also carries the true Total " +
                     "row count and summary Statistics for the measured columns over the full filtered set.")]
        [ServiceOperation("RespMessageQueuePerformanceCounterList", OperationKind.Read, Idempotent = true)]
        public async Task<PayloadResult<RespMessageQueuePerformanceCounterDto>> ListAsync(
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
                "Exact match against QueueId (1=Archive, 2=Case, 3=Activation watcher, 4=Notification, 5=Webhook, 6=Process, 7=Tag, 8=Asynchronous invocation, 9=Graph, 10=Hold leg); null matches every row.")]
            int? queueId = null,
            [Description(
                "Percentage (0-100) chance of including each row that already matches every other filter, evaluated independently per row -- e.g. 10 returns roughly a random one-tenth of matching rows, not the newest tenth. Omit for the normal most-recent-first behaviour. Not surfaced in any admin UI; intended for an agent building an unbiased baseline sample of activity to compare against later, rather than for browsing.")]
            double? samplePercentage = null,
            [Description(
                "Column to sort by (e.g. 'createdDate', 'depth', 'queueName'); omitted sorts most-recent-first, and a name that is not a column of the list is refused.")]
            string? sortField = null,
            [Description(
                "'asc' for ascending or 'desc' for descending; omitted sorts descending, and anything else is refused.")]
            string? sortDirection = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("RespMessageQueuePerformanceCounter", "List", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            var clampedSamplePercentage = samplePercentage.HasValue
                ? Math.Clamp(samplePercentage.Value, 0.0, 100.0)
                : (double?)null;

            from ??= DateTime.UtcNow.AddHours(-1);
            to ??= DateTime.UtcNow;

            if (log.IsDebugEnabled)
            {
                log.Debug($"RespMessageQueuePerformanceCounter.List: entry take={clampedTake} user={userName}");
            }

            try
            {
                EnsurePermitted("RespMessageQueuePerformanceCounter.List");

                var result = await new GetRespMessageQueuePerformanceCounterListQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(permissionValidation.Landlord, clampedTake, from, to, queueId,
                        clampedSamplePercentage, MaxListTake, sortField, sortDirection, token)
                    .ConfigureAwait(false);

                var dtos = result.Rows.Select(r => new RespMessageQueuePerformanceCounterDto(
                    r.Id, r.CreatedDate.GetValueOrDefault(), r.TenantRegistryId.GetValueOrDefault(),
                    r.EntityAnalysisModelName, r.QueueId.GetValueOrDefault(),
                    ((RespMessageQueueKind)r.QueueId.GetValueOrDefault()).Describe(), r.Depth.GetValueOrDefault(),
                    r.Enqueued.GetValueOrDefault(), r.Processed.GetValueOrDefault(), r.Requeued.GetValueOrDefault(),
                    r.DeadLettered.GetValueOrDefault(), r.Instance)).ToList();

                var total = result.Total;

                var statistics = result.Statistics;

                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"RespMessageQueuePerformanceCounter.List: {dtos.Count} rows user={userName}");
                }

                return new PayloadResult<RespMessageQueuePerformanceCounterDto>(dtos, total, statistics);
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
                    log.Debug($"RespMessageQueuePerformanceCounter.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"RespMessageQueuePerformanceCounter.List: unexpected failure user={userName}", ex);
                throw;
            }
        }
    }
}