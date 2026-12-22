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
using Jube.Data.Helpers;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Payload;
using Jube.Dto.RespConnectionEvent;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.RespConnectionEvent;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;
using StackExchange.Redis;

namespace Jube.Service.RespConnectionEvent
{
    public sealed class RespConnectionEventService
    {
        private const int MaxListTake = 100000;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly RespConnectionEventRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private RespConnectionEventService(DbContext dbContext, string userName, int tenantRegistryId,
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
            repository = new RespConnectionEventRepository(dbContext);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;
        public static bool RequiresLandlord => true;

        public static Task<RespConnectionEventService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<RespConnectionEventService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(RespConnectionEventResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("RespConnectionEvent.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[RespConnectionEventResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"RespConnectionEvent.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[RespConnectionEventResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new RespConnectionEventService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists captured Jube.Cache.CacheService ConnectionMultiplexer events -- ConnectionFailed, " +
                     "ConnectionRestored, ErrorMessage, InternalError, ConfigurationChanged and " +
                     "ConfigurationChangedBroadcast -- plus ReconnectRetry rows raised from StackExchange.Redis' " +
                     "own exponential-backoff decision point each time it retries the connection (RetryCount, " +
                     "BackoffMilliseconds and a TransactionsImpacted snapshot of in-flight cache calls), most " +
                     "recent first when no sort is given, capped at 'take' rows (max 100000, default " +
                     "100000). Each of from/to defaults independently to the last hour when omitted. Not " +
                     "scoped to any Model or tenant. Optionally restrict to a date range (by OccurredDate), " +
                     "an exact eventTypeId/connectionTypeId/failureTypeId match, and/or a case-insensitive " +
                     "substring search against EndPoint, Message or Exception -- filter by eventTypeId=1 " +
                     "(ConnectionFailed) to see only outages, or failureTypeId for a specific failure kind " +
                     "(e.g. SocketClosed). Optionally apply samplePercentage on top of every other filter to " +
                     "draw a random subset instead of the most recent rows -- useful for taking an unbiased " +
                     "baseline sample of activity to compare later, rather than only ever seeing the latest, " +
                     "potentially unrepresentative rows. The response also carries the true Total row count " +
                     "(ignoring 'take') and summary Statistics for this DTO's continuous measured columns " +
                     "(RetryCount, BackoffMilliseconds, TransactionsImpacted) over the full filtered set.")]
        [ServiceOperation("RespConnectionEventList", OperationKind.Read, Idempotent = true)]
        public async Task<PayloadResult<RespConnectionEventDto>> ListAsync(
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
                "Exact match against EventTypeId (1=ConnectionFailed, 2=ConnectionRestored, 3=ErrorMessage, 4=InternalError, 5=ConfigurationChanged, 6=ConfigurationChangedBroadcast, 7=ReconnectRetry); null matches every row.")]
            int? eventTypeId = null,
            [Description(
                "Exact match against ConnectionTypeId (StackExchange.Redis' ConnectionType enum: 0=None, 1=Interactive, 2=Subscription); null matches every row.")]
            int? connectionTypeId = null,
            [Description(
                "Exact match against FailureTypeId (StackExchange.Redis' ConnectionFailureType enum); null matches every row.")]
            int? failureTypeId = null,
            [Description(
                "Case-insensitive substring match against EndPoint, Message or Exception; null or empty matches every row.")]
            string? search = null,
            [Description(
                "Percentage (0-100) chance of including each row that already matches every other filter, evaluated independently per row -- e.g. 10 returns roughly a random one-tenth of matching rows, not the newest tenth. Omit for the normal most-recent-first behaviour. Not surfaced in any admin UI; intended for an agent building an unbiased baseline sample of activity to compare against later, rather than for browsing.")]
            double? samplePercentage = null,
            [Description(
                "Column to sort by (e.g. 'occurredDate', 'retryCount', 'backoffMilliseconds'); omitted sorts most-recent-first, and a name that is not a column of the list is refused.")]
            string? sortField = null,
            [Description(
                "'asc' for ascending or 'desc' for descending; omitted sorts descending, and anything else is refused.")]
            string? sortDirection = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("RespConnectionEvent", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            var clampedSamplePercentage = samplePercentage.HasValue
                ? Math.Clamp(samplePercentage.Value, 0.0, 100.0)
                : (double?)null;

            from ??= DateTime.UtcNow.AddHours(-1);
            to ??= DateTime.UtcNow;

            if (log.IsDebugEnabled)
            {
                log.Debug($"RespConnectionEvent.List: entry take={clampedTake} user={userName}");
            }

            try
            {
                EnsurePermitted("RespConnectionEvent.List");

                var rows = await repository.GetLastAsync(clampedTake, from, to, eventTypeId, connectionTypeId,
                        failureTypeId, search, clampedSamplePercentage, sortField, sortDirection, token)
                    .ConfigureAwait(false);

                var dtos = rows.Select(r => new RespConnectionEventDto(
                    r.Id, r.OccurredDate.GetValueOrDefault(), r.EventTypeId.GetValueOrDefault(),
                    DescribeEventType((RespConnectionEventType)r.EventTypeId.GetValueOrDefault()),
                    SensitiveTextRedactor.Redact(r.EndPoint),
                    r.ConnectionTypeId, DescribeConnectionType(r.ConnectionTypeId), r.FailureTypeId,
                    DescribeFailureType(r.FailureTypeId), r.Origin, SensitiveTextRedactor.Redact(r.Message),
                    SensitiveTextRedactor.Redact(r.Exception),
                    r.CreatedDate.GetValueOrDefault(), r.Instance, r.RetryCount, r.BackoffMilliseconds,
                    r.TransactionsImpacted)).ToList();

                var total = await repository.CountAsync(from, to, eventTypeId, connectionTypeId, failureTypeId,
                    search, clampedSamplePercentage, token).ConfigureAwait(false);

                var statistics = await repository
                    .GetStatisticsAsync(from, to, eventTypeId, connectionTypeId, failureTypeId, search,
                        clampedSamplePercentage, MaxListTake, token)
                    .ConfigureAwait(false);

                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"RespConnectionEvent.List: {dtos.Count} rows user={userName}");
                }

                return new PayloadResult<RespConnectionEventDto>(dtos, total, statistics);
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
                    log.Debug($"RespConnectionEvent.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"RespConnectionEvent.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private static string DescribeEventType(RespConnectionEventType eventType)
        {
            return eventType switch
            {
                RespConnectionEventType.ConnectionFailed => "ConnectionFailed",
                RespConnectionEventType.ConnectionRestored => "ConnectionRestored",
                RespConnectionEventType.ErrorMessage => "ErrorMessage",
                RespConnectionEventType.InternalError => "InternalError",
                RespConnectionEventType.ConfigurationChanged => "ConfigurationChanged",
                RespConnectionEventType.ConfigurationChangedBroadcast => "ConfigurationChangedBroadcast",
                RespConnectionEventType.ReconnectRetry => "ReconnectRetry",
                _ => "Unknown"
            };
        }

        private static string? DescribeConnectionType(int? connectionTypeId)
        {
            if (!connectionTypeId.HasValue)
            {
                return null;
            }

            return Enum.IsDefined(typeof(ConnectionType), connectionTypeId.Value)
                ? ((ConnectionType)connectionTypeId.Value).ToString()
                : "Unknown";
        }

        private static string? DescribeFailureType(int? failureTypeId)
        {
            if (!failureTypeId.HasValue)
            {
                return null;
            }

            return Enum.IsDefined(typeof(ConnectionFailureType), failureTypeId.Value)
                ? ((ConnectionFailureType)failureTypeId.Value).ToString()
                : "Unknown";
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

            throw new ForbiddenException(strings[RespConnectionEventResources.PermissionDenied], permissions);
        }
    }
}