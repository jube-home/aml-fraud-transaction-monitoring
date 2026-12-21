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
using Jube.Dto.Query.Health;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Query.Health;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Query.Health;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.Health
{
    public sealed class HealthService
    {
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly HealthGate gate;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private HealthService(string userName, int tenantRegistryId, PermissionValidation permissionValidation,
            HealthGate gate, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus, IStringLocalizer strings)
        {
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.gate = gate;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static bool RequiresLandlord => true;

        public static Task<HealthService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, HealthGate gate,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, gate,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<HealthService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, HealthGate gate,
            ILog auditLog, CancellationToken token)
        {
            var strings = stringLocalizerFactory.Create(typeof(HealthResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("Health.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[HealthResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"Health.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[HealthResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new HealthService(userName, resolvedTenantRegistryId.Value, permissionValidation, gate, log,
                auditLog, serviceChangeBus, strings);
        }

        [Description("Returns the health of the platform now, in one call: every First Responder check evaluated " +
                     "over a window ending now, each with its value, threshold and status, and one breach flag " +
                     "that is true when any Alert check crossed its active threshold. Nothing is kept. Use it to " +
                     "answer what the state of the platform is now; for a past period, a contrast with the period " +
                     "before or a kept record, start a First Responder report instead. Pass the families the " +
                     "question is about, since every family takes longer.")]
        [ServiceOperation("HealthGet", OperationKind.Read, Idempotent = true)]
        public async Task<HealthDto> GetAsync(
            [Description(
                "The window and the families to evaluate. Both are optional: the window defaults to the node's default, usually 5 minutes, and the families to every family.")]
            HealthRequestDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("Health", "Get", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted();

                var result = await EvaluateAsync(gate, model, strings, true, token).ConfigureAwait(false);

                op.Rows(result.Checks.Count);

                return result;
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
            catch (BusyException)
            {
                op.Outcome("busy");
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
                log.Error($"Health.Get: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public static async Task<HealthDto> EvaluateAsync(HealthGate gate, HealthRequestDto? model,
            IStringLocalizer strings, bool includeSubjects, CancellationToken token)
        {
            var request = model ?? new HealthRequestDto();
            var validation = await new HealthRequestDtoValidator(strings).ValidateAsync(request, token)
                .ConfigureAwait(false);

            if (!validation.IsValid)
            {
                throw new DtoValidationException(validation);
            }

            var result = await gate.EvaluateAsync(request.WindowMinutes ?? gate.Options.WindowMinutes,
                             request.Family ?? [], token).ConfigureAwait(false)
                         ?? throw new BusyException(strings[HealthResources.Busy], HealthGate.RetryAfter);

            return includeSubjects ? result : HealthMapper.WithoutSubjects(result);
        }

        private void EnsurePermitted()
        {
            if (permissionValidation.Landlord)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"Health.Get: permission denied (landlord only) user={userName}");
            }

            throw new ForbiddenException(strings[HealthResources.PermissionDenied], permissions);
        }
    }
}