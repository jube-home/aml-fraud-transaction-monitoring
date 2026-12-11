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
using Jube.Dto.Repository.PlatformHold;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.PlatformHold;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.PlatformHold;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.PlatformHold
{
    public sealed class PlatformHoldService
    {
        private const int MaxHistoryTake = 500;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly PlatformHoldNodeRepository nodes;
        private readonly PermissionValidation permissionValidation;
        private readonly PlatformHoldRepository platformHolds;
        private readonly IValidator<PlatformHoldRequestDto> requestValidator;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly PlatformHoldVersionRepository versions;

        private PlatformHoldService(DbContext dbContext, string userName, int tenantRegistryId,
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
            platformHolds = new PlatformHoldRepository(dbContext);
            versions = new PlatformHoldVersionRepository(dbContext);
            nodes = new PlatformHoldNodeRepository(dbContext);
            requestValidator = new PlatformHoldRequestDtoValidator(strings);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static bool RequiresLandlord => true;

        public static Task<PlatformHoldService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<PlatformHoldService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(PlatformHoldResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("PlatformHold.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[PlatformHoldResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"PlatformHold.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[PlatformHoldResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new PlatformHoldService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        public async Task<PlatformHoldDto> GetAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("PlatformHold", "Get", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("PlatformHold.Get");

                var row = await platformHolds.GetAsync(token).ConfigureAwait(false) ??
                          throw new NotFoundException(strings[PlatformHoldResources.HoldNotFound]);

                var reported = await nodes.GetOrderByInstanceAsync(token).ConfigureAwait(false);

                op.Rows(reported.Count);

                return PlatformHoldMapper.ToDto(row, reported, DateTime.UtcNow);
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
                log.Error($"PlatformHold.Get: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public async Task<PlatformHoldDto> SetAsync(PlatformHoldRequestDto model, CancellationToken token = default)
        {
            using var op = OperationScope.Start("PlatformHold", "Set", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("PlatformHold.Set");

                var results = await requestValidator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"PlatformHold.Set: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var reason = string.IsNullOrWhiteSpace(model.Reason) ? null : model.Reason.Trim();

                var outcome = await platformHolds.SetAsync(model.Held, reason, model.Version, userName, token)
                    .ConfigureAwait(false);

                switch (outcome)
                {
                    case PlatformHoldWriteOutcome.NotFound:
                        throw new NotFoundException(strings[PlatformHoldResources.HoldNotFound]);
                    case PlatformHoldWriteOutcome.Conflict:
                        throw new ConflictException(strings[PlatformHoldResources.VersionConflict]);
                    case PlatformHoldWriteOutcome.Written:
                    default:
                        break;
                }

                var row = await platformHolds.GetAsync(token).ConfigureAwait(false) ??
                          throw new NotFoundException(strings[PlatformHoldResources.HoldNotFound]);

                var reported = await nodes.GetOrderByInstanceAsync(token).ConfigureAwait(false);

                op.Updated();
                op.Version(row.Version);

                return PlatformHoldMapper.ToDto(row, reported, DateTime.UtcNow);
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
                log.Error($"PlatformHold.Set: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public async Task<List<PlatformHoldVersionDto>> ListHistoryAsync(int take = 100,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("PlatformHold", "ListHistory", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("PlatformHold.ListHistory");

                var rows = await versions.GetOrderByVersionDescAsync(Math.Clamp(take, 1, MaxHistoryTake), token)
                    .ConfigureAwait(false);

                op.Rows(rows.Count);

                return [.. rows.Select(PlatformHoldMapper.ToDto)];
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
                log.Error($"PlatformHold.ListHistory: unexpected failure user={userName}", ex);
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

            throw new ForbiddenException(strings[PlatformHoldResources.PermissionDenied], permissions);
        }
    }
}
