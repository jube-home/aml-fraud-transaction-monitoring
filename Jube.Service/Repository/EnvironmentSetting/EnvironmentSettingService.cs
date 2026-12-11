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

using FluentValidation;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.EnvironmentSetting;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.EnvironmentSetting;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.EnvironmentSetting;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.EnvironmentSetting
{
    public sealed class EnvironmentSettingService
    {
        private const int MaxHistoryTake = 500;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly EnvironmentSettingRepository environmentSettings;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IValidator<EnvironmentSettingOverrideRequestDto> requestValidator;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly EnvironmentSettingVersionRepository versions;

        private EnvironmentSettingService(DbContext dbContext, string userName, int tenantRegistryId,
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
            environmentSettings = new EnvironmentSettingRepository(dbContext);
            versions = new EnvironmentSettingVersionRepository(dbContext);
            requestValidator = new EnvironmentSettingOverrideRequestDtoValidator(strings);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static bool RequiresLandlord => true;

        public static Task<EnvironmentSettingService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<EnvironmentSettingService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(EnvironmentSettingResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("EnvironmentSetting.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[EnvironmentSettingResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"EnvironmentSetting.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[EnvironmentSettingResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EnvironmentSettingService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        public async Task<List<EnvironmentSettingInstanceDto>> ListInstancesAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("EnvironmentSetting", "ListInstances", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("EnvironmentSetting.ListInstances");

                var rows = await environmentSettings.GetInstanceSummariesAsync(token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return [.. rows.Select(EnvironmentSettingMapper.ToDto)];
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EnvironmentSetting.ListInstances: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public async Task<List<EnvironmentSettingDto>> ListAsync(string instance, CancellationToken token = default)
        {
            using var op = OperationScope.Start("EnvironmentSetting", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("EnvironmentSetting.List");

                var rows = await environmentSettings.GetByInstanceOrderByKeyAsync(instance, token)
                    .ConfigureAwait(false);

                if (rows.Count == 0)
                {
                    throw new NotFoundException(strings[EnvironmentSettingResources.InstanceNotFound]);
                }

                op.Rows(rows.Count);

                return [.. rows.Select(EnvironmentSettingMapper.ToDto)];
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EnvironmentSetting.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public async Task<EnvironmentSettingDto> SetOverrideAsync(EnvironmentSettingOverrideRequestDto model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EnvironmentSetting", "SetOverride", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("EnvironmentSetting.SetOverride");

                var results = await requestValidator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"EnvironmentSetting.SetOverride: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var overrideValue = string.IsNullOrEmpty(model.OverrideValue) ? null : model.OverrideValue;

                var outcome = await environmentSettings.SetOverrideAsync(model.Instance, model.Key, overrideValue,
                    model.AllInstances, model.Version, userName, token).ConfigureAwait(false);

                switch (outcome)
                {
                    case EnvironmentSettingWriteOutcome.NotFound:
                        throw new NotFoundException(strings[EnvironmentSettingResources.SettingNotFound]);
                    case EnvironmentSettingWriteOutcome.Conflict:
                        throw new ConflictException(strings[EnvironmentSettingResources.VersionConflict]);
                    case EnvironmentSettingWriteOutcome.Written:
                    default:
                        break;
                }

                var row = await environmentSettings.GetByInstanceKeyAsync(model.Instance, model.Key, token)
                    .ConfigureAwait(false) ?? throw new NotFoundException(
                    strings[EnvironmentSettingResources.SettingNotFound]);

                op.Updated();
                op.Version(row.Version);

                return EnvironmentSettingMapper.ToDto(row);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EnvironmentSetting.SetOverride: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public async Task<List<EnvironmentSettingVersionDto>> ListHistoryAsync(string instance, string key,
            int take = 100, CancellationToken token = default)
        {
            using var op = OperationScope.Start("EnvironmentSetting", "ListHistory", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("EnvironmentSetting.ListHistory");

                var rows = await versions.GetByInstanceKeyOrderByVersionDescAsync(instance, key,
                    Math.Clamp(take, 1, MaxHistoryTake), token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return [.. rows.Select(EnvironmentSettingMapper.ToDto)];
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EnvironmentSetting.ListHistory: unexpected failure user={userName}", ex);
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

            throw new ForbiddenException(strings[EnvironmentSettingResources.PermissionDenied], permissions);
        }
    }
}
