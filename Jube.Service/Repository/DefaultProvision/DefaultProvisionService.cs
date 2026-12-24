/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.ComponentModel;
using System.Text.Json;
using Jube.Data.Context;
using Jube.Data.Extensions;
using Jube.Data.Query.GetDefaultProvisionStateQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Dto.Repository.DefaultProvision;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.DefaultProvision;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using Jube.Service.Repository.DefaultProvision.Models;
using Jube.Service.Security;
using Jube.Validations.Repository.DefaultProvision;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.DefaultProvision
{
    public sealed class DefaultProvisionService
    {
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly DefaultProvisionRepository latchRepository;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizerFactory stringLocalizerFactory;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly DefaultProvisionAreaValidator areaValidator;

        private DefaultProvisionService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizerFactory stringLocalizerFactory, IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.stringLocalizerFactory = stringLocalizerFactory;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            latchRepository = new DefaultProvisionRepository(dbContext, tenantRegistryId);
            areaValidator = new DefaultProvisionAreaValidator(strings, DefaultProvisionAreas.RegisteredAreas);
        }

        public static IReadOnlyList<int> RequiredPermissions => DefaultProvisionAreas.ProvisionPermissions;

        public static IReadOnlyList<int> StateRequiredPermissions => DefaultProvisionAreas.StatePermissions;

        public static IReadOnlyList<int> VisualisationRequiredPermissions =>
            DefaultProvisionAreas.ProvisionPermissionsOf(DefaultArea.Visualisation);

        public static IReadOnlyList<int> VisualisationStateRequiredPermissions =>
            DefaultProvisionAreas.StatePermissionsOf(DefaultArea.Visualisation);

        public static IReadOnlyList<int> ProcessRequiredPermissions =>
            DefaultProvisionAreas.ProvisionPermissionsOf(DefaultArea.Process);

        public static IReadOnlyList<int> ProcessStateRequiredPermissions =>
            DefaultProvisionAreas.StatePermissionsOf(DefaultArea.Process);

        public static IReadOnlyList<int> RoleRequiredPermissions =>
            DefaultProvisionAreas.ProvisionPermissionsOf(DefaultArea.Role);

        public static IReadOnlyList<int> RoleStateRequiredPermissions =>
            DefaultProvisionAreas.StatePermissionsOf(DefaultArea.Role);

        public static IReadOnlyList<int> WorkingCalendarRequiredPermissions =>
            DefaultProvisionAreas.ProvisionPermissionsOf(DefaultArea.WorkingCalendar);

        public static IReadOnlyList<int> WorkingCalendarStateRequiredPermissions =>
            DefaultProvisionAreas.StatePermissionsOf(DefaultArea.WorkingCalendar);

        public static bool RequiresLandlord => false;

        public static Task<DefaultProvisionService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<DefaultProvisionService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(DefaultProvisionResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("DefaultProvision.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[DefaultProvisionResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"DefaultProvision.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[DefaultProvisionResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new DefaultProvisionService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, stringLocalizerFactory, strings);
        }

        [Description("Returns whether the default dashboards of the report library have been provisioned for the " +
                     "tenant, who did it and when, and what a reset would do: how many are still as shipped, how " +
                     "many a person has changed and how many are missing. Changes nothing.")]
        [ServiceOperation("DefaultProvisionVisualisationState", OperationKind.Read, Idempotent = true)]
        public Task<DefaultProvisionStateDto> VisualisationStateAsync(CancellationToken token = default)
        {
            return StateAsync((int)DefaultArea.Visualisation, token);
        }

        [Description("Copies the default dashboards of the report library into the tenant, once. The copies are " +
                     "granted to the caller's own role. A tenant that has already been provisioned cannot be " +
                     "provisioned again and must reset instead. Nothing is removed.")]
        [ServiceOperation("DefaultProvisionVisualisationProvision", OperationKind.Write)]
        public Task<DefaultProvisionResultDto> VisualisationProvisionAsync(CancellationToken token = default)
        {
            return ProvisionAsync((int)DefaultArea.Visualisation, token);
        }

        [Description("Brings the tenant's provisioned default dashboards back to what the platform ships. Unchanged " +
                     "default dashboards are replaced with a fresh copy, a default dashboard a person changed is " +
                     "kept as the tenant's own renamed copy with a fresh default beside it, so nothing a person " +
                     "changed is lost, deleted defaults come back, and a dashboard a person created is never " +
                     "touched. Only for a tenant that has already been provisioned.")]
        [ServiceOperation("DefaultProvisionVisualisationReset", OperationKind.Write, Destructive = true)]
        public Task<DefaultProvisionResultDto> VisualisationResetAsync(CancellationToken token = default)
        {
            return ResetAsync((int)DefaultArea.Visualisation, token);
        }

        [Description("Returns whether the default processes and decision tables of the process library have been " +
                     "provisioned for the tenant, who did it and when, and what a reset would do: how many are still " +
                     "as shipped, how many a person has changed and how many are missing. Changes nothing.")]
        [ServiceOperation("DefaultProvisionProcessState", OperationKind.Read, Idempotent = true)]
        public Task<DefaultProvisionStateDto> ProcessStateAsync(CancellationToken token = default)
        {
            return StateAsync((int)DefaultArea.Process, token);
        }

        [Description("Copies the default processes and decision tables of the process library into the tenant, once. " +
                     "The copies arrive approved, as version 1. A tenant that has already been provisioned cannot be " +
                     "provisioned again and must reset instead. Nothing is removed.")]
        [ServiceOperation("DefaultProvisionProcessProvision", OperationKind.Write)]
        public Task<DefaultProvisionResultDto> ProcessProvisionAsync(CancellationToken token = default)
        {
            return ProvisionAsync((int)DefaultArea.Process, token);
        }

        [Description("Brings the tenant's provisioned default processes back to what the platform ships. Unchanged " +
                     "default processes are replaced with a fresh approved version, a default process a person " +
                     "edited, suspended or retired stays exactly where it is under its own key, unrenamed and " +
                     "reported as kept, because other processes call a process by its key, so nothing a person " +
                     "changed is lost, deleted defaults come back, and a process a person created is never touched. " +
                     "Only for a tenant that has already been provisioned.")]
        [ServiceOperation("DefaultProvisionProcessReset", OperationKind.Write, Destructive = true)]
        public Task<DefaultProvisionResultDto> ProcessResetAsync(CancellationToken token = default)
        {
            return ResetAsync((int)DefaultArea.Process, token);
        }

        [Description("Returns whether the default security roles with their permissions have been provisioned for " +
                     "the tenant, who did it and when, and what a reset would do: how many are still as shipped, how " +
                     "many a person has changed and how many are missing. Changes nothing.")]
        [ServiceOperation("DefaultProvisionRoleState", OperationKind.Read, Idempotent = true)]
        public Task<DefaultProvisionStateDto> RoleStateAsync(CancellationToken token = default)
        {
            return StateAsync((int)DefaultArea.Role, token);
        }

        [Description("Copies the default security roles with their permissions into the tenant, once. Refused unless " +
                     "the caller holds every permission the default roles carry. A tenant that has already been " +
                     "provisioned cannot be provisioned again and must reset instead. Nothing is removed.")]
        [ServiceOperation("DefaultProvisionRoleProvision", OperationKind.Write)]
        public Task<DefaultProvisionResultDto> RoleProvisionAsync(CancellationToken token = default)
        {
            return ProvisionAsync((int)DefaultArea.Role, token);
        }

        [Description("Brings the tenant's provisioned default security roles back to what the platform ships. Each " +
                     "default role gets its default permissions and its default name back, its users stay in it, a " +
                     "locked role is left as it is, a deleted default role is created again, and a role a person " +
                     "created is never touched. Only for a tenant that has already been provisioned.")]
        [ServiceOperation("DefaultProvisionRoleReset", OperationKind.Write, Destructive = true)]
        public Task<DefaultProvisionResultDto> RoleResetAsync(CancellationToken token = default)
        {
            return ResetAsync((int)DefaultArea.Role, token);
        }

        [Description("Returns whether the default working calendar that process deadlines are counted in have been " +
                     "provisioned for the tenant, who did it and when, and what a reset would do: how many are still " +
                     "as shipped, how many a person has changed and how many are missing. Changes nothing.")]
        [ServiceOperation("DefaultProvisionWorkingCalendarState", OperationKind.Read, Idempotent = true)]
        public Task<DefaultProvisionStateDto> WorkingCalendarStateAsync(CancellationToken token = default)
        {
            return StateAsync((int)DefaultArea.WorkingCalendar, token);
        }

        [Description("Copies the default working calendar that process deadlines are counted in into the tenant, " +
                     "once. A calendar the tenant already has is adopted as it stands. A tenant that has already " +
                     "been provisioned cannot be provisioned again and must reset instead. Nothing is removed.")]
        [ServiceOperation("DefaultProvisionWorkingCalendarProvision", OperationKind.Write)]
        public Task<DefaultProvisionResultDto> WorkingCalendarProvisionAsync(CancellationToken token = default)
        {
            return ProvisionAsync((int)DefaultArea.WorkingCalendar, token);
        }

        [Description("Brings the tenant's provisioned default working calendar back to what the platform ships. The " +
                     "working hours go back to the standard week, the time zone and the holidays are kept as they " +
                     "are, and a calendar a person created is never touched. Only for a tenant that has already been " +
                     "provisioned.")]
        [ServiceOperation("DefaultProvisionWorkingCalendarReset", OperationKind.Write, Destructive = true)]
        public Task<DefaultProvisionResultDto> WorkingCalendarResetAsync(CancellationToken token = default)
        {
            return ResetAsync((int)DefaultArea.WorkingCalendar, token);
        }

        public async Task<DefaultProvisionStateDto> StateAsync(int areaId, CancellationToken token = default)
        {
            using var op = OperationScope.Start("DefaultProvision", "State", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                var area = await ResolveAreaAsync(areaId, token).ConfigureAwait(false);

                EnsurePermitted([.. area.ProvisionPermissions, .. area.ReadPermissions], "DefaultProvision.State");

                var latch = await latchRepository.GetByAreaAsync((short)area.Area, token).ConfigureAwait(false);
                var preview = await new GetDefaultProvisionStateQuery(dbContext)
                    .ExecuteAsync(tenantRegistryId, area.Area, token).ConfigureAwait(false);

                return DefaultProvisionMapper.ToState(area.Area, latch, preview);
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
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                op.Error(ex);
                log.Error($"DefaultProvision.State: unexpected failure user={userName} area={areaId}", ex);

                throw new FailedException(strings[DefaultProvisionResources.GenericFailure], ex);
            }
        }

        public async Task<DefaultProvisionResultDto> ProvisionAsync(int areaId, CancellationToken token = default)
        {
            using var op = OperationScope.Start("DefaultProvision", "Provision", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                var area = await ResolveAreaAsync(areaId, token).ConfigureAwait(false);

                EnsurePermitted(area.ProvisionPermissions, "DefaultProvision.Provision");
                await RunExtraGuardAsync(area, token).ConfigureAwait(false);

                var roleGuid = await ResolveCallerRoleAsync(token).ConfigureAwait(false);
                var names = await BuildNamesAsync(area, token).ConfigureAwait(false);
                var latchId = 0;

                var outcome = await dbContext.InTransactionAsync(async () =>
                {
                    var latch = await latchRepository.InsertAsync((short)area.Area, userName, token)
                        .ConfigureAwait(false);

                    if (latch is null)
                    {
                        throw new ConflictException(strings[DefaultProvisionResources.AlreadyProvisioned]);
                    }

                    latchId = latch.Id;

                    return await InsertDefaultsAsync(area.Area, roleGuid, names, latch.Generation, token)
                        .ConfigureAwait(false);
                }, token).ConfigureAwait(false);

                op.Entity(latchId);
                op.Created();
                op.Rows(outcome.Copied);

                Publish(area, ServiceChangeKind.Created, latchId);

                return DefaultProvisionMapper.ToResult(area.Area, outcome);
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
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                op.Error(ex);
                log.Error($"DefaultProvision.Provision: unexpected failure user={userName} area={areaId}", ex);

                throw new FailedException(strings[DefaultProvisionResources.GenericFailure], ex);
            }
        }

        public async Task<DefaultProvisionResultDto> ResetAsync(int areaId, CancellationToken token = default)
        {
            using var op = OperationScope.Start("DefaultProvision", "Reset", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                var area = await ResolveAreaAsync(areaId, token).ConfigureAwait(false);

                EnsurePermitted(area.ProvisionPermissions, "DefaultProvision.Reset");
                await RunExtraGuardAsync(area, token).ConfigureAwait(false);

                var roleGuid = await ResolveCallerRoleAsync(token).ConfigureAwait(false);
                var names = await BuildNamesAsync(area, token).ConfigureAwait(false);
                var latchId = 0;

                var outcome = await dbContext.InTransactionAsync(async () =>
                {
                    var latch = await latchRepository.GetByAreaAsync((short)area.Area, token).ConfigureAwait(false)
                                ?? throw new ConflictException(strings[DefaultProvisionResources.NotProvisioned]);

                    var marked = await latchRepository.MarkResetAsync(latch.Id, latch.Generation, userName, token)
                                     .ConfigureAwait(false)
                                 ?? throw new ConflictException(strings[DefaultProvisionResources.StateChanged]);

                    latchId = marked.Id;

                    return await ResetDefaultsAsync(area.Area, roleGuid, names, marked.Generation, token)
                        .ConfigureAwait(false);
                }, token).ConfigureAwait(false);

                op.Entity(latchId);
                op.Updated();
                op.Rows(outcome.Copied + outcome.Replaced);

                Publish(area, ServiceChangeKind.Updated, latchId);

                return DefaultProvisionMapper.ToResult(area.Area, outcome);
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
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                op.Error(ex);
                log.Error($"DefaultProvision.Reset: unexpected failure user={userName} area={areaId}", ex);

                throw new FailedException(strings[DefaultProvisionResources.GenericFailure], ex);
            }
        }

        internal static async Task<IReadOnlyList<string>> TemplateKeysAsync(DbContext dbContext, DefaultArea area,
            CancellationToken token = default)
        {
            switch (area)
            {
                case DefaultArea.Visualisation:
                    var registries = await new DefaultVisualisationRegistryRepository(dbContext).GetAsync(token)
                        .ConfigureAwait(false);
                    var datasources = await new DefaultVisualisationRegistryDatasourceRepository(dbContext)
                        .GetAsync(token).ConfigureAwait(false);
                    var parameters = await new DefaultVisualisationRegistryParameterRepository(dbContext)
                        .GetAsync(token).ConfigureAwait(false);

                    return
                    [
                        .. registries.Select(s => s.Key),
                        .. datasources.Select(s => s.Key),
                        .. parameters.Select(s => s.Key)
                    ];
                case DefaultArea.Process:
                    var processes = await new DefaultProcessDefinitionRepository(dbContext).GetAsync(token)
                        .ConfigureAwait(false);

                    return [.. processes.Select(s => s.Key)];
                case DefaultArea.Role:
                    var roles = await new DefaultRoleRegistryRepository(dbContext).GetAsync(token)
                        .ConfigureAwait(false);

                    return [.. roles.Select(s => s.Key)];
                case DefaultArea.WorkingCalendar:
                    var calendars = await new DefaultWorkingCalendarRepository(dbContext).GetAsync(token)
                        .ConfigureAwait(false);

                    return [.. calendars.Select(s => s.Key)];
                default:
                    throw new ArgumentOutOfRangeException(nameof(area), area, null);
            }
        }

        private async Task<DefaultProvisionAreaDefinition> ResolveAreaAsync(int areaId, CancellationToken token)
        {
            var validation = await areaValidator.ValidateAsync(new DefaultProvisionAreaRequestDto { AreaId = areaId },
                token).ConfigureAwait(false);

            if (validation.IsValid)
            {
                return DefaultProvisionAreas.Find(areaId)
                       ?? throw new NotFoundException(strings[DefaultProvisionResources.AreaInvalid]);
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"DefaultProvision: validation failed user={userName} area={areaId}");
            }

            throw new DtoValidationException(validation);
        }

        private void EnsurePermitted(int[] specifications, string operation)
        {
            if (permissionValidation.Landlord || permissionValidation.Validate(specifications))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{operation}: permission denied user={userName}");
            }

            throw new ForbiddenException(strings[DefaultProvisionResources.PermissionDenied], specifications);
        }

        private async Task RunExtraGuardAsync(DefaultProvisionAreaDefinition area, CancellationToken token)
        {
            if (area.ExtraGuard is null)
            {
                return;
            }

            try
            {
                await area.ExtraGuard(dbContext, tenantRegistryId, permissionValidation, token).ConfigureAwait(false);
            }
            catch (ForbiddenException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"DefaultProvision.{area.Area}: guard denied user={userName}");
                }

                throw new ForbiddenException(strings[DefaultProvisionResources.GuardDenied],
                    ex.RequiredSpecifications);
            }
        }

        private async Task<Guid> ResolveCallerRoleAsync(CancellationToken token)
        {
            var user = await new UserRegistryRepository(dbContext, tenantRegistryId)
                .GetByNameAsync(userName, token).ConfigureAwait(false);

            if (user is not null && user.RoleRegistryGuid != Guid.Empty)
            {
                return user.RoleRegistryGuid;
            }

            if (!permissionValidation.Landlord)
            {
                throw new NotFoundException(strings[DefaultProvisionResources.RoleNotFound]);
            }

            var administrator = await new RoleRegistryRepository(dbContext, tenantRegistryId)
                .GetByNameAsync("Administrator", token).ConfigureAwait(false);

            return administrator?.Guid
                   ?? throw new NotFoundException(strings[DefaultProvisionResources.RoleNotFound]);
        }

        private async Task<string> BuildNamesAsync(DefaultProvisionAreaDefinition area, CancellationToken token)
        {
            var localiser = stringLocalizerFactory.Create(area.ResourcesType);
            var names = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

            foreach (var key in await TemplateKeysAsync(dbContext, area.Area, token).ConfigureAwait(false))
            {
                var entry = new Dictionary<string, string>(StringComparer.Ordinal);
                var name = localiser[$"{key}.Name"];
                var description = localiser[$"{key}.Description"];

                if (!name.ResourceNotFound)
                {
                    entry["Name"] = name.Value;
                }

                if (!description.ResourceNotFound)
                {
                    entry["Description"] = description.Value;
                }

                if (entry.Count > 0)
                {
                    names[key] = entry;
                }
            }

            return JsonSerializer.Serialize(names);
        }

        private Task<DefaultProvisionOutcome> InsertDefaultsAsync(DefaultArea area, Guid roleRegistryGuid,
            string names, int generation, CancellationToken token)
        {
            return area switch
            {
                DefaultArea.Visualisation => new VisualisationRegistryRepository(dbContext, tenantRegistryId)
                    .InsertDefaultsAsync(userName, roleRegistryGuid, names, generation, token),
                DefaultArea.Process => new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                    .InsertDefaultsAsync(names, generation, token),
                DefaultArea.Role => new RoleRegistryRepository(dbContext, tenantRegistryId)
                    .InsertDefaultsAsync(userName, names, generation, token),
                DefaultArea.WorkingCalendar => new WorkingCalendarRepository(dbContext, tenantRegistryId, userName)
                    .InsertDefaultsAsync(names, generation, token),
                _ => throw new ArgumentOutOfRangeException(nameof(area), area, null)
            };
        }

        private Task<DefaultProvisionOutcome> ResetDefaultsAsync(DefaultArea area, Guid roleRegistryGuid,
            string names, int generation, CancellationToken token)
        {
            return area switch
            {
                DefaultArea.Visualisation => new VisualisationRegistryRepository(dbContext, tenantRegistryId)
                    .ResetDefaultsAsync(userName, roleRegistryGuid, names, generation, token),
                DefaultArea.Process => new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                    .ResetDefaultsAsync(names, generation, token),
                DefaultArea.Role => new RoleRegistryRepository(dbContext, tenantRegistryId)
                    .ResetDefaultsAsync(userName, names, generation, token),
                DefaultArea.WorkingCalendar => new WorkingCalendarRepository(dbContext, tenantRegistryId, userName)
                    .ResetDefaultsAsync(names, generation, token),
                _ => throw new ArgumentOutOfRangeException(nameof(area), area, null)
            };
        }

        private void Publish(DefaultProvisionAreaDefinition area, ServiceChangeKind kind, int entityId)
        {
            ObservedChangePublish.FireAndForget(serviceChangeBus, new ServiceChangeEvent(
                    area.ChangeArea, tenantRegistryId, kind, entityId, null, userName, DateTimeOffset.UtcNow,
                    Guid.NewGuid().ToString("N")), log, $"DefaultProvision.{area.Area}");
        }
    }
}