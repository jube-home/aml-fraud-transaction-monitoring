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

using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.UserNotification;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.UserNotification;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.CaseReport;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.UserNotification
{
    public sealed class UserNotificationService
    {
        private const int MaximumTake = 50;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly CaseRepository caseRepository;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly UserNotificationRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private UserNotificationService(DbContext dbContext, string userName, int tenantRegistryId, ILog log,
            ILog auditLog, IServiceChangeBus serviceChangeBus)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            repository = new UserNotificationRepository(dbContext, tenantRegistryId);
            caseRepository = new CaseRepository(dbContext, userName);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<UserNotificationService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<UserNotificationService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(UserNotificationResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("UserNotification.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[UserNotificationResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is not null)
            {
                return new UserNotificationService(dbContext, userName, resolvedTenantRegistryId.Value, log, auditLog,
                    serviceChangeBus);
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"UserNotification.Create: user '{userName}' resolves to no tenant; refusing.");
            }

            throw new NotAuthenticatedException(strings[UserNotificationResources.NotAuthenticated]);
        }

        public async Task<List<UserNotificationDto>> ListAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("UserNotification", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"UserNotification.List: entry user={userName}");
            }

            try
            {
                var rows = await repository
                    .GetByRecipientUserOrderByCreatedDateDescActiveOnlyAsync(userName, MaximumTake, token)
                    .ConfigureAwait(false);

                var caseIds = rows.Where(w => w.CaseId.HasValue).Select(s => s.CaseId!.Value).Distinct().ToList();

                var visible = (await caseRepository.GetVisibleIdsActiveOnlyAsync(caseIds, token)
                    .ConfigureAwait(false)).ToHashSet();

                var holdsReports = await CaseReportService.HoldsAnyAsync(dbContext, userName, log, token)
                    .ConfigureAwait(false);

                var dtos = rows
                    .Where(w => !w.CaseId.HasValue || visible.Contains(w.CaseId.Value))
                    .Where(w => holdsReports || !IsCaseReportKind(w.KindId))
                    .Select(UserNotificationMapper.ToDto)
                    .ToList();

                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"UserNotification.List: {dtos.Count} rows user={userName}");
                }

                return dtos;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"UserNotification.List: unexpected failure user={userName}", ex);

                throw;
            }
        }

        public async Task MarkReadAsync(Guid guid, CancellationToken token = default)
        {
            using var op = OperationScope.Start("UserNotification", "MarkRead", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"UserNotification.MarkRead: entry guid={guid} user={userName}");
            }

            try
            {
                var rows = await repository.MarkReadAsync(userName, guid, token)
                    .ConfigureAwait(false);

                op.Rows(rows);
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"UserNotification.MarkRead: unexpected failure guid={guid} user={userName}", ex);

                throw;
            }
        }

        public async Task<int> MarkAllReadAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("UserNotification", "MarkAllRead", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"UserNotification.MarkAllRead: entry user={userName}");
            }

            try
            {
                var rows = await repository.MarkAllReadAsync(userName, token)
                    .ConfigureAwait(false);

                op.Rows(rows);

                return rows;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"UserNotification.MarkAllRead: unexpected failure user={userName}", ex);

                throw;
            }
        }

        private static bool IsCaseReportKind(short kindId)
        {
            return kindId is (short)NotificationKind.CaseReportAwaitingApproval
                or (short)NotificationKind.CaseReportDecided or (short)NotificationKind.CaseReportFeedback;
        }
    }
}