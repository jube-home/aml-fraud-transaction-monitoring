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
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Filter;
using Jube.Dto.Repository.EntityAnalysisModelSynchronisationSchedule;
using Jube.Dto.Validation;
using Jube.Resources;
using Jube.Service.Agent;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.EntityAnalysisModelSynchronisationSchedule;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.EntityAnalysisModelSynchronisationSchedule;
using log4net;
using Microsoft.Extensions.Localization;
using ScheduleRepository = Jube.Data.Repository.EntityAnalysisModelSynchronisationScheduleRepository;

namespace Jube.Service.Repository.EntityAnalysisModelSynchronisationSchedule
{
    public sealed class EntityAnalysisModelSynchronisationScheduleService
    {
        private const int MaxListTake = 200;
        private static readonly int[] permissions = [5];
        private readonly ILog auditLog;
        private readonly DynamicEnvironment.DynamicEnvironment? dynamicEnvironment;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly ScheduleRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly EntityAnalysisModelSynchronisationScheduleDtoValidator validator;

        private EntityAnalysisModelSynchronisationScheduleService(DbContext dbContext, string userName,
            int tenantRegistryId, PermissionValidation permissionValidation, ILog log, ILog auditLog,
            IServiceChangeBus serviceChangeBus, IStringLocalizer strings,
            DynamicEnvironment.DynamicEnvironment? dynamicEnvironment)
        {
            this.dynamicEnvironment = dynamicEnvironment;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            repository = new ScheduleRepository(dbContext, userName);
            validator = new EntityAnalysisModelSynchronisationScheduleDtoValidator(strings);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<EntityAnalysisModelSynchronisationScheduleService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token: token);
        }

        public static Task<EntityAnalysisModelSynchronisationScheduleService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), dynamicEnvironment, token);
        }

        internal static async Task<EntityAnalysisModelSynchronisationScheduleService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, ILog auditLog,
            DynamicEnvironment.DynamicEnvironment? dynamicEnvironment = null, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(EntityAnalysisModelSynchronisationScheduleResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("EntityAnalysisModelSynchronisationSchedule.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(
                    strings[EntityAnalysisModelSynchronisationScheduleResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"EntityAnalysisModelSynchronisationSchedule.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(
                    strings[EntityAnalysisModelSynchronisationScheduleResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EntityAnalysisModelSynchronisationScheduleService(dbContext, userName,
                resolvedTenantRegistryId.Value, permissionValidation, log, auditLog, serviceChangeBus, strings,
                dynamicEnvironment);
        }

        [Description("Returns the most recently scheduled model-synchronisation row for the caller's tenant -- " +
                     "the date and time every node in the cluster is next expected to synchronise its compiled " +
                     "models by. When a model is given, the newest row that applies to that model is returned: " +
                     "either one scheduled for that model alone or one scheduled for the whole tenant. Without a " +
                     "model only whole-tenant rows are considered. Returns null when nothing applicable has ever " +
                     "been scheduled.")]
        [ServiceOperation("EntityAnalysisModelSynchronisationScheduleGetCurrent", OperationKind.Read,
            Idempotent = true)]
        public async Task<EntityAnalysisModelSynchronisationScheduleDto?> GetCurrentAsync(
            [Description("Optional model to find the current schedule for; omit for the whole tenant.")]
            int? entityAnalysisModelId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelSynchronisationSchedule", "GetCurrent", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelSynchronisationSchedule.GetCurrent: entry user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelSynchronisationSchedule.GetCurrent");
                var schedulePoco = await repository.GetCurrentAsync(entityAnalysisModelId, token)
                    .ConfigureAwait(false);

                if (schedulePoco == null)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"EntityAnalysisModelSynchronisationSchedule.GetCurrent: no schedule found user={userName}");
                    }

                    return null;
                }

                op.Entity(schedulePoco.Id);

                return EntityAnalysisModelSynchronisationScheduleMapper.ToDto(schedulePoco);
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
                    log.Debug($"EntityAnalysisModelSynchronisationSchedule.GetCurrent: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"EntityAnalysisModelSynchronisationSchedule.GetCurrent: unexpected failure user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Lists scheduled model-synchronisation rows for the caller's tenant, ordered by Id, capped " +
                     "at 'take' rows (max 200). Call again with 'afterId' set to the last returned Id to page " +
                     "through the rest.")]
        [ServiceOperation("EntityAnalysisModelSynchronisationScheduleList", OperationKind.Read, Idempotent = true)]
        public async Task<PagedResult<EntityAnalysisModelSynchronisationScheduleDto>> ListAsync(
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelSynchronisationSchedule", "ListPaged", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelSynchronisationSchedule.ListPaged: entry take={clampedTake} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelSynchronisationSchedule.ListPaged");

                var ordered = (await repository.GetAsync(token).ConfigureAwait(false))
                    .OrderBy(o => o.Id)
                    .Where(w => !afterId.HasValue || w.Id > afterId.Value)
                    .ToList();

                var page = ordered.Take(clampedTake).ToList();

                op.Rows(page.Count);

                return new PagedResult<EntityAnalysisModelSynchronisationScheduleDto>(
                    EntityAnalysisModelSynchronisationScheduleMapper.ToDto(page));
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
                    log.Debug($"EntityAnalysisModelSynchronisationSchedule.ListPaged: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"EntityAnalysisModelSynchronisationSchedule.ListPaged: unexpected failure user={userName}", ex);

                throw;
            }
        }

        [Description("Lists the fields a query builder JSON filter over Synchronisation " +
                     "Schedules may use, with each field's type, the operators allowed for it " +
                     "and what it means. Use them as rule ids in " +
                     "EntityAnalysisModelSynchronisationScheduleFilter and " +
                     "EntityAnalysisModelSynchronisationScheduleCount.")]
        [ServiceOperation("EntityAnalysisModelSynchronisationScheduleFilterFields", OperationKind.Read,
            Idempotent = true)]
        public async Task<List<FilterFieldDto>> FilterFieldsAsync(
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelSynchronisationSchedule", "FilterFields", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelSynchronisationSchedule.FilterFields: entry user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelSynchronisationSchedule.FilterFields");
                await Task.CompletedTask.ConfigureAwait(false);
                var result = DtoFilter.Fields<EntityAnalysisModelSynchronisationScheduleDto>();
                op.Rows(result.Count);

                return result;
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

                log.Error(
                    $"EntityAnalysisModelSynchronisationSchedule.FilterFields: unexpected failure user={userName}", ex);

                throw;
            }
        }

        [Description("Returns the Synchronisation Schedules in the caller's tenant matching " +
                     "query builder JSON (the same format as the rule builder, over the fields " +
                     "from EntityAnalysisModelSynchronisationScheduleFilterFields), ordered by " +
                     "id and capped at 'take' rows (max 200). If 'more' is true, call again " +
                     "with 'afterId' set to the last returned Id to continue. Invalid JSON is " +
                     "not an error: Valid is false and Errors gives each problem with its JSON " +
                     "path.")]
        [ServiceOperation("EntityAnalysisModelSynchronisationScheduleFilter", OperationKind.Read, Idempotent = true)]
        public async Task<FilterResultDto<EntityAnalysisModelSynchronisationScheduleDto>> FilterAsync(
            [Description(
                "Query builder JSON selecting the Synchronisation Schedules, using the fields from EntityAnalysisModelSynchronisationScheduleFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelSynchronisationSchedule", "Filter", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelSynchronisationSchedule.Filter: entry take={take} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelSynchronisationSchedule.Filter");

                var rows = EntityAnalysisModelSynchronisationScheduleMapper.ToDto(await repository.GetAsync(token)
                    .ConfigureAwait(false));

                var result = DtoFilter.Filter(rows, builderJson, take, afterId, d => d.Id);
                op.Rows(result.Items.Count);

                return result;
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
                log.Error($"EntityAnalysisModelSynchronisationSchedule.Filter: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Counts the Synchronisation Schedules in the caller's tenant matching " +
                     "query builder JSON (over the fields from " +
                     "EntityAnalysisModelSynchronisationScheduleFilterFields; empty counts " +
                     "all), optionally broken down by the values of one field. Invalid JSON is " +
                     "not an error: Valid is false and Errors gives each problem with its JSON " +
                     "path.")]
        [ServiceOperation("EntityAnalysisModelSynchronisationScheduleCount", OperationKind.Read, Idempotent = true)]
        public async Task<FilterCountResultDto> CountAsync(
            [Description(
                "Query builder JSON selecting the Synchronisation Schedules, using the fields from EntityAnalysisModelSynchronisationScheduleFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description(
                "A field from EntityAnalysisModelSynchronisationScheduleFilterFields to count the matching rows by, e.g. Active; empty for a single total.")]
            string? groupBy = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelSynchronisationSchedule", "Count", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelSynchronisationSchedule.Count: entry groupBy={groupBy} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelSynchronisationSchedule.Count");

                var rows = EntityAnalysisModelSynchronisationScheduleMapper.ToDto(await repository.GetAsync(token)
                    .ConfigureAwait(false));

                var result = DtoFilter.Count(rows, builderJson, groupBy);
                op.Rows(result.Count);

                return result;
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
                log.Error($"EntityAnalysisModelSynchronisationSchedule.Count: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Schedules model synchronisation across the cluster for the caller's tenant. When " +
                     "EntityAnalysisModelId is given only that model is synchronised and the tenant's other " +
                     "models are left as they are; when it is omitted every model in the tenant is. When " +
                     "ScheduleDate is omitted, the server schedules it for the current time -- an immediate " +
                     "'Synchronise Now'. Not idempotent -- calling twice creates two rows.")]
        [ServiceOperation("EntityAnalysisModelSynchronisationScheduleCreate", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelSynchronisationScheduleDto> InsertAsync(
            [Description("The synchronisation schedule to create.")]
            EntityAnalysisModelSynchronisationScheduleDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelSynchronisationSchedule", "Create", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelSynchronisationSchedule.Create: entry user={userName} scheduleDate={model?.ScheduleDate}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("EntityAnalysisModelSynchronisationSchedule.Create");

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelSynchronisationSchedule.Create: validation failed user={userName} " +
                            $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var unknownModel = await UnknownModelAsync(model, token).ConfigureAwait(false);

                if (unknownModel is not null)
                {
                    throw new DtoValidationException(new ValidationResult([unknownModel]));
                }

                await EnsureWithinRateLimitAsync(model.EntityAnalysisModelId, token).ConfigureAwait(false);

                var saved = await repository
                    .InsertAsync(EntityAnalysisModelSynchronisationScheduleMapper.ToPoco(model), token)
                    .ConfigureAwait(false);

                op.Entity(saved.Id);
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"EntityAnalysisModelSynchronisationSchedule.Create: created Id={saved.Id} scheduleDate={saved.ScheduleDate} user={userName}");
                }

                return EntityAnalysisModelSynchronisationScheduleMapper.ToDto(saved);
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
            catch (RateLimitedException)
            {
                op.Outcome("rate-limited");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelSynchronisationSchedule.Create: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"EntityAnalysisModelSynchronisationSchedule.Create: unexpected failure user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Validates a Synchronisation Schedule without saving it, running every check a create " +
                     "would run, and returns each failure. Nothing is stored or changed.")]
        [ServiceOperation("EntityAnalysisModelSynchronisationScheduleValidate", OperationKind.Read, Idempotent = true)]
        public async Task<ValidationResultDto> ValidateAsync(
            [Description("The Synchronisation Schedule to validate.")]
            EntityAnalysisModelSynchronisationScheduleDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelSynchronisationSchedule", "Validate", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelSynchronisationSchedule.Validate: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("EntityAnalysisModelSynchronisationSchedule.Validate");

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);
                var unknownModel = await UnknownModelAsync(model, token).ConfigureAwait(false);

                if (unknownModel is not null)
                {
                    results.Errors.Add(unknownModel);
                }

                op.Rows(results.Errors.Count);

                return ValidationResultMapper.ToDto(results);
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

                log.Error($"EntityAnalysisModelSynchronisationSchedule.Validate: unexpected failure user={userName}",
                    ex);

                throw;
            }
        }

        private int Limit(string key, int fallback)
        {
            return int.TryParse(dynamicEnvironment?.AppSettings(key), out var value) && value > 0
                ? value
                : fallback;
        }

        private async Task EnsureWithinRateLimitAsync(int? entityAnalysisModelId, CancellationToken token)
        {
            var since = DateTime.UtcNow.AddMinutes(-Limit("SynchronisationScheduleWindowMinutes", 10));

            var perTenant = Limit("SynchronisationScheduleMaxPerTenant", 100);
            var perModel = Limit("SynchronisationScheduleMaxPerModel", 30);

            var tenantCount = await repository.CountCreatedSinceAsync(since, null, token).ConfigureAwait(false);
            var modelCount = entityAnalysisModelId.HasValue
                ? await repository.CountCreatedSinceAsync(since, entityAnalysisModelId, token).ConfigureAwait(false)
                : 0;

            if (tenantCount < perTenant && modelCount < perModel)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"EntityAnalysisModelSynchronisationSchedule.Create: rate limited user={userName} " +
                         $"tenant={tenantRegistryId} tenantCount={tenantCount} modelCount={modelCount}");
            }

            throw new RateLimitedException(
                strings[EntityAnalysisModelSynchronisationScheduleResources.ScheduleRateLimited]);
        }

        private async Task<ValidationFailure?> UnknownModelAsync(
            EntityAnalysisModelSynchronisationScheduleDto model, CancellationToken token)
        {
            if (!model.EntityAnalysisModelId.HasValue || await repository
                    .ExistsEntityAnalysisModelAsync(model.EntityAnalysisModelId.Value, token).ConfigureAwait(false))
            {
                return null;
            }

            return new ValidationFailure(nameof(model.EntityAnalysisModelId),
                strings[EntityAnalysisModelSynchronisationScheduleResources.ModelNotFound])
            {
                ErrorCode = "ModelNotFound"
            };
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[EntityAnalysisModelSynchronisationScheduleResources.PermissionDenied],
                permissions);
        }
    }
}