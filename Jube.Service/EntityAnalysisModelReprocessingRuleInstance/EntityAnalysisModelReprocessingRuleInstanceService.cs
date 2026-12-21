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

using Jube.BackgroundJobs;
using Jube.Data.Helpers.Exceptions;
using System.ComponentModel;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.EntityAnalysisModelReprocessingRuleInstance;
using Jube.Dto.Filter;
using Jube.Dto.Options;
using Jube.Dto.Validation;
using Jube.Resources;
using Jube.Service.Agent;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.EntityAnalysisModelReprocessingRuleInstance;
using Jube.Service.Observability;
using Jube.Service.Query.JobAwait;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.EntityAnalysisModelReprocessingRuleInstance;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.EntityAnalysisModelReprocessingRuleInstance
{
    using ReprocessingRuleInstancePoco = Data.Poco.EntityAnalysisModelReprocessingRuleInstance;

    public sealed class EntityAnalysisModelReprocessingRuleInstanceService
    {
        private const int MaxListTake = 200;
        private static readonly int[] permissions = ReprocessingPermissions.Read;
        private static readonly int[] triggerPermissions = ReprocessingPermissions.TriggerRun;
        private static readonly int[] stopPermissions = ReprocessingPermissions.StopRun;
        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly EntityAnalysisModelReprocessingRuleRepository ruleRepository;
        private readonly EntityAnalysisModelReprocessingRuleInstanceRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly EntityAnalysisModelReprocessingRuleInstanceDtoValidator validator;

        private EntityAnalysisModelReprocessingRuleInstanceService(DbContext dbContext, string userName,
            int tenantRegistryId, PermissionValidation permissionValidation, ILog log, ILog auditLog,
            IServiceChangeBus serviceChangeBus, IStringLocalizer strings)
        {
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            repository = new EntityAnalysisModelReprocessingRuleInstanceRepository(dbContext, userName);

            ruleRepository = new EntityAnalysisModelReprocessingRuleRepository(dbContext, userName);
            validator = new EntityAnalysisModelReprocessingRuleInstanceDtoValidator(ruleRepository, strings,
                new EntityAnalysisModelRepository(dbContext, userName));
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;
        public static IReadOnlyList<int> TriggerPermissions => triggerPermissions;
        public static IReadOnlyList<int> StopPermissions => stopPermissions;

        public static Task<EntityAnalysisModelReprocessingRuleInstanceService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<EntityAnalysisModelReprocessingRuleInstanceService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(EntityAnalysisModelReprocessingRuleInstanceResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("EntityAnalysisModelReprocessingRuleInstance.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(
                    strings[EntityAnalysisModelReprocessingRuleInstanceResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"EntityAnalysisModelReprocessingRuleInstance.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(
                    strings[EntityAnalysisModelReprocessingRuleInstanceResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EntityAnalysisModelReprocessingRuleInstanceService(dbContext, userName,
                resolvedTenantRegistryId.Value, permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists every Reprocessing Rule instance visible to the calling user's tenant. Unbounded -- " +
                     "intended for the administrative page, not for agent tooling (use the bounded list operation " +
                     "instead).")]
        public async Task<List<EntityAnalysisModelReprocessingRuleInstanceDto>> GetAsync(
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelReprocessingRuleInstance", "List", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelReprocessingRuleInstance.List: entry user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelReprocessingRuleInstance.List");

                var dtos = ToDtos(await repository.GetAsync(token).ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelReprocessingRuleInstance.List: {dtos.Count} rows user={userName}");
                }

                return dtos;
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
                    log.Debug($"EntityAnalysisModelReprocessingRuleInstance.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"EntityAnalysisModelReprocessingRuleInstance.List: unexpected failure user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Lists Reprocessing Rule instances belonging to the given Reprocessing Rule, scoped to the " +
                     "calling user's tenant, newest first; the newest 200 are returned.")]
        [ServiceOperation("EntityAnalysisModelReprocessingRuleInstanceGetByEntityAnalysisModelReprocessingId",
            OperationKind.Read, Idempotent = true)]
        public async Task<List<EntityAnalysisModelReprocessingRuleInstanceDto>>
            GetByEntityAnalysisModelReprocessingIdAsync(
                [Description("Numeric identifier of the parent Reprocessing Rule.")]
                int entityAnalysisModelReprocessingId,
                CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelReprocessingRuleInstance",
                "ListByEntityAnalysisModelReprocessingId", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelReprocessingRuleInstance.ListByEntityAnalysisModelReprocessingId: entry entityAnalysisModelReprocessingId={entityAnalysisModelReprocessingId} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelReprocessingRuleInstance.ListByEntityAnalysisModelReprocessingId");

                var dtos = ToDtos(await repository
                    .GetByEntityAnalysisModelsReprocessingRuleIdAsync(entityAnalysisModelReprocessingId, token)
                    .ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"EntityAnalysisModelReprocessingRuleInstance.ListByEntityAnalysisModelReprocessingId: {dtos.Count} rows entityAnalysisModelReprocessingId={entityAnalysisModelReprocessingId} user={userName}");
                }

                return dtos;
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
                    log.Debug(
                        $"EntityAnalysisModelReprocessingRuleInstance.ListByEntityAnalysisModelReprocessingId: cancelled entityAnalysisModelReprocessingId={entityAnalysisModelReprocessingId} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"EntityAnalysisModelReprocessingRuleInstance.ListByEntityAnalysisModelReprocessingId: unexpected failure entityAnalysisModelReprocessingId={entityAnalysisModelReprocessingId} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Returns one Reprocessing Rule instance by its numeric identifier, scoped to the calling " +
                     "user's tenant. Returns null when the row does not exist or is not visible to the caller. " +
                     "To wait for the reprocessing to end, pass waitSeconds: the call then answers when the " +
                     "StatusId is final (4 Completed, 5 Failed) or when the wait is over, whichever is first, so " +
                     "there is no need to read it again and again. Reprocessing can take many minutes; an " +
                     "instance returned with another StatusId is still running, not failed.")]
        [ServiceOperation("EntityAnalysisModelReprocessingRuleInstanceGet", OperationKind.Read, Idempotent = true)]
        public async Task<EntityAnalysisModelReprocessingRuleInstanceDto?> GetByIdAsync(
            [Description("Numeric identifier of the Reprocessing Rule instance.")]
            int id,
            [Description("How many seconds to wait for the reprocessing to reach a final StatusId before answering; " +
                         "0, the default, answers at once. At most 150.")]
            int waitSeconds = 0,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelReprocessingRuleInstance", "Get", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelReprocessingRuleInstance.Get: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelReprocessingRuleInstance.Get");

                var reprocessingRuleInstance = await JobAwaiter.WaitAsync(
                        read => repository.GetByIdAsync(id, read),
                        instance => instance is null || instance.StatusId is 4 or 5, waitSeconds, token)
                    .ConfigureAwait(false);

                if (reprocessingRuleInstance == null)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"EntityAnalysisModelReprocessingRuleInstance.Get: id={id} not found or not visible to tenant user={userName}");
                    }

                    return null;
                }

                op.Entity(reprocessingRuleInstance.Id);

                return ToDto(reprocessingRuleInstance);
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
                    log.Debug($"EntityAnalysisModelReprocessingRuleInstance.Get: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"EntityAnalysisModelReprocessingRuleInstance.Get: unexpected failure id={id} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Lists Reprocessing Rule instances for the caller's tenant, ordered by id, capped at " +
                     "'take' rows (max 200). If 'more' is true, call again with 'afterId' set to the last " +
                     "returned Id to continue.")]
        [ServiceOperation("EntityAnalysisModelReprocessingRuleInstanceList", OperationKind.Read, Idempotent = true)]
        public async Task<PagedResult<EntityAnalysisModelReprocessingRuleInstanceDto>> ListAsync(
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelReprocessingRuleInstance", "ListPaged", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelReprocessingRuleInstance.ListPaged: entry take={clampedTake} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelReprocessingRuleInstance.ListPaged");

                var ordered = (await repository.GetAsync(token).ConfigureAwait(false))
                    .OrderBy(o => o.Id)
                    .Where(w => !afterId.HasValue || w.Id > afterId.Value)
                    .ToList();

                var page = ordered.Take(clampedTake).ToList();

                op.Rows(page.Count);

                return new PagedResult<EntityAnalysisModelReprocessingRuleInstanceDto>(
                    ToDtos(page));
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
                    log.Debug($"EntityAnalysisModelReprocessingRuleInstance.ListPaged: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"EntityAnalysisModelReprocessingRuleInstance.ListPaged: unexpected failure user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Lists the fields a query builder JSON filter over Reprocessing Rule " +
                     "Instances may use, with each field's type, the operators allowed for it " +
                     "and what it means. Use them as rule ids in " +
                     "EntityAnalysisModelReprocessingRuleInstanceFilter and " +
                     "EntityAnalysisModelReprocessingRuleInstanceCount.")]
        [ServiceOperation("EntityAnalysisModelReprocessingRuleInstanceFilterFields", OperationKind.Read,
            Idempotent = true)]
        public async Task<List<FilterFieldDto>> FilterFieldsAsync(
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelReprocessingRuleInstance", "FilterFields", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelReprocessingRuleInstance.FilterFields: entry user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelReprocessingRuleInstance.FilterFields");
                await Task.CompletedTask.ConfigureAwait(false);
                var result = DtoFilter.Fields<EntityAnalysisModelReprocessingRuleInstanceDto>();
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
                    $"EntityAnalysisModelReprocessingRuleInstance.FilterFields: unexpected failure user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Returns the Reprocessing Rule Instances in the caller's tenant matching " +
                     "query builder JSON (the same format as the rule builder, over the fields " +
                     "from EntityAnalysisModelReprocessingRuleInstanceFilterFields), ordered by " +
                     "id and capped at 'take' rows (max 200). If 'more' is true, call again " +
                     "with 'afterId' set to the last returned Id to continue. Invalid JSON is " +
                     "not an error: Valid is false and Errors gives each problem with its JSON " +
                     "path.")]
        [ServiceOperation("EntityAnalysisModelReprocessingRuleInstanceFilter", OperationKind.Read, Idempotent = true)]
        public async Task<FilterResultDto<EntityAnalysisModelReprocessingRuleInstanceDto>> FilterAsync(
            [Description(
                "Query builder JSON selecting the Reprocessing Rule Instances, using the fields from EntityAnalysisModelReprocessingRuleInstanceFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelReprocessingRuleInstance", "Filter", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelReprocessingRuleInstance.Filter: entry take={take} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelReprocessingRuleInstance.Filter");

                var rows = ToDtos(await repository.GetAsync(token).ConfigureAwait(false));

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

                log.Error($"EntityAnalysisModelReprocessingRuleInstance.Filter: unexpected failure user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Counts the Reprocessing Rule Instances in the caller's tenant matching " +
                     "query builder JSON (over the fields from " +
                     "EntityAnalysisModelReprocessingRuleInstanceFilterFields; empty counts " +
                     "all), optionally broken down by the values of one field. Invalid JSON is " +
                     "not an error: Valid is false and Errors gives each problem with its JSON " +
                     "path.")]
        [ServiceOperation("EntityAnalysisModelReprocessingRuleInstanceCount", OperationKind.Read, Idempotent = true)]
        public async Task<FilterCountResultDto> CountAsync(
            [Description(
                "Query builder JSON selecting the Reprocessing Rule Instances, using the fields from EntityAnalysisModelReprocessingRuleInstanceFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description(
                "A field from EntityAnalysisModelReprocessingRuleInstanceFilterFields to count the matching rows by, e.g. Active; empty for a single total.")]
            string? groupBy = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelReprocessingRuleInstance", "Count", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelReprocessingRuleInstance.Count: entry groupBy={groupBy} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelReprocessingRuleInstance.Count");

                var rows = ToDtos(await repository.GetAsync(token).ConfigureAwait(false));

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
                log.Error($"EntityAnalysisModelReprocessingRuleInstance.Count: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Registers a new Reprocessing Rule instance under a Reprocessing Rule in the caller's " +
                     "tenant, which queues a run that rewrites the archive records it matches. Status and counts are " +
                     "server-assigned. Refused while any run on the same Model is unfinished (conflict) and when the " +
                     "Reprocessing Rule or its Model is inactive. A run requested while the platform is held waits " +
                     "until the hold is released. Not idempotent.")]
        [ServiceOperation("EntityAnalysisModelReprocessingRuleInstanceCreate", OperationKind.Write,
            Idempotent = false)]
        public async Task<EntityAnalysisModelReprocessingRuleInstanceDto> InsertAsync(
            [Description("The Reprocessing Rule instance to create.")]
            EntityAnalysisModelReprocessingRuleInstanceDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelReprocessingRuleInstance", "Create", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelReprocessingRuleInstance.Create: entry user={userName} entityAnalysisModelReprocessingRuleId={model?.EntityAnalysisModelReprocessingRuleId}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("EntityAnalysisModelReprocessingRuleInstance.Create", triggerPermissions);

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelReprocessingRuleInstance.Create: validation failed user={userName} " +
                            $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                ReprocessingRuleInstancePoco saved;

                try
                {
                    saved = await repository
                        .InsertByExistingUpdateUncompletedAsync(
                            EntityAnalysisModelReprocessingRuleInstanceMapper.ToPoco(model), token)
                        .ConfigureAwait(false);

                    JobWakeSignal.Signal(JobWakeNames.Reprocessing);
                }
                catch (ReprocessingRunActiveException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelReprocessingRuleInstance.Create: entityAnalysisModelReprocessingRuleId={model.EntityAnalysisModelReprocessingRuleId} refused, the model has an uncompleted instance of rule {ex.EntityAnalysisModelReprocessingRuleId} user={userName}");
                    }

                    throw await ConflictAsync(model.EntityAnalysisModelReprocessingRuleId, ex, token)
                        .ConfigureAwait(false);
                }

                op.Entity(saved.Id);
                op.Version(saved.Version);
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"EntityAnalysisModelReprocessingRuleInstance.Create: created Id={saved.Id} " +
                        $"entityAnalysisModelReprocessingRuleId={saved.EntityAnalysisModelReprocessingRuleId} user={userName}");
                }

                return ToDto(saved);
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
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelReprocessingRuleInstance.Create: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"EntityAnalysisModelReprocessingRuleInstance.Create: unexpected failure user={userName}", ex);

                throw;
            }
        }

        [Description("Validates a Reprocessing Rule Instance without saving it, running every check a create " +
                     "(Id 0) or an update (any other Id) would run, and returns each failure. Nothing is " +
                     "stored or changed.")]
        [ServiceOperation("EntityAnalysisModelReprocessingRuleInstanceValidate", OperationKind.Read, Idempotent = true)]
        public async Task<ValidationResultDto> ValidateAsync(
            [Description("The Reprocessing Rule Instance to validate.")]
            EntityAnalysisModelReprocessingRuleInstanceDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelReprocessingRuleInstance", "Validate", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelReprocessingRuleInstance.Validate: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("EntityAnalysisModelReprocessingRuleInstance.Validate", triggerPermissions);

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);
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

                log.Error($"EntityAnalysisModelReprocessingRuleInstance.Validate: unexpected failure user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Triggers a new reprocessing run for a Reprocessing Rule in the caller's tenant: creates a " +
                     "new instance at StatusId 0 (Not Allocated). The run rewrites the archive records it matches. " +
                     "Refused while any run on the same Model is unfinished (StatusId not 4 Completed or 5 Failed) " +
                     "and when the Reprocessing Rule or its Model is inactive. A run requested while the platform is " +
                     "held waits until the hold is released.")]
        [ServiceOperation("EntityAnalysisModelReprocessingRuleInstanceInsertByExistingUpdateUncompleted",
            OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelReprocessingRuleInstanceDto> InsertByExistingUpdateUncompletedAsync(
            [Description("The Reprocessing Rule instance to create; only EntityAnalysisModelReprocessingRuleId " +
                         "is meaningful, every other field is server-assigned.")]
            EntityAnalysisModelReprocessingRuleInstanceDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelReprocessingRuleInstance",
                "CreateByExistingUpdateUncompleted", userName, tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelReprocessingRuleInstance.CreateByExistingUpdateUncompleted: entry user={userName} entityAnalysisModelReprocessingRuleId={model?.EntityAnalysisModelReprocessingRuleId}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("EntityAnalysisModelReprocessingRuleInstance.CreateByExistingUpdateUncompleted",
                    triggerPermissions);

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelReprocessingRuleInstance.CreateByExistingUpdateUncompleted: validation failed user={userName} " +
                            $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                ReprocessingRuleInstancePoco saved;

                try
                {
                    saved = await repository
                        .InsertByExistingUpdateUncompletedAsync(
                            EntityAnalysisModelReprocessingRuleInstanceMapper.ToPoco(model), token)
                        .ConfigureAwait(false);

                    JobWakeSignal.Signal(JobWakeNames.Reprocessing);
                }
                catch (ReprocessingRunActiveException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelReprocessingRuleInstance.CreateByExistingUpdateUncompleted: entityAnalysisModelReprocessingRuleId={model.EntityAnalysisModelReprocessingRuleId} refused, the model has an uncompleted instance of rule {ex.EntityAnalysisModelReprocessingRuleId} user={userName}");
                    }

                    throw await ConflictAsync(model.EntityAnalysisModelReprocessingRuleId, ex, token)
                        .ConfigureAwait(false);
                }

                op.Entity(saved.Id);
                op.Version(saved.Version);
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"EntityAnalysisModelReprocessingRuleInstance.CreateByExistingUpdateUncompleted: created Id={saved.Id} " +
                        $"entityAnalysisModelReprocessingRuleId={saved.EntityAnalysisModelReprocessingRuleId} user={userName}");
                }

                return ToDto(saved);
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
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"EntityAnalysisModelReprocessingRuleInstance.CreateByExistingUpdateUncompleted: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"EntityAnalysisModelReprocessingRuleInstance.CreateByExistingUpdateUncompleted: unexpected failure user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Deletes a Reprocessing Rule instance in the caller's tenant by its Id.")]
        [ServiceOperation("EntityAnalysisModelReprocessingRuleInstanceDelete", OperationKind.Delete,
            Idempotent = true, Destructive = true)]
        public async Task DeleteAsync(
            [Description("Numeric identifier of the Reprocessing Rule instance to delete.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelReprocessingRuleInstance", "Delete", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelReprocessingRuleInstance.Delete: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelReprocessingRuleInstance.Delete", stopPermissions);

                try
                {
                    await repository.DeleteAsync(id, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelReprocessingRuleInstance.Delete: id={id} not found, already deleted, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException("The Reprocessing Rule instance was not found.", ex);
                }

                op.Entity(id);
                op.Deleted();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"EntityAnalysisModelReprocessingRuleInstance.Delete: soft-deleted Id={id} user={userName}");
                }
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelReprocessingRuleInstance.Delete: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"EntityAnalysisModelReprocessingRuleInstance.Delete: unexpected failure id={id} user={userName}",
                    ex);

                throw;
            }
        }

        private EntityAnalysisModelReprocessingRuleInstanceDto ToDto(ReprocessingRuleInstancePoco poco)
        {
            var dto = EntityAnalysisModelReprocessingRuleInstanceMapper.ToDto(poco);
            dto.FailureReason = FailureReason(dto.FailureCategoryId);

            return dto;
        }

        private List<EntityAnalysisModelReprocessingRuleInstanceDto> ToDtos(
            IEnumerable<ReprocessingRuleInstancePoco> source)
        {
            return [.. source.Select(ToDto)];
        }

        private string? FailureReason(int? failureCategoryId)
        {
            var key = (ReprocessingFailureCategory?)failureCategoryId switch
            {
                ReprocessingFailureCategory.Unexpected =>
                    EntityAnalysisModelReprocessingRuleInstanceResources.FailureUnexpected,
                ReprocessingFailureCategory.RuleNotLoaded =>
                    EntityAnalysisModelReprocessingRuleInstanceResources.FailureRuleNotLoaded,
                ReprocessingFailureCategory.RuleEmptyOrUnparsed =>
                    EntityAnalysisModelReprocessingRuleInstanceResources.FailureRuleEmptyOrUnparsed,
                ReprocessingFailureCategory.RuleNotCompiled =>
                    EntityAnalysisModelReprocessingRuleInstanceResources.FailureRuleNotCompiled,
                ReprocessingFailureCategory.RuleHasNoMatch =>
                    EntityAnalysisModelReprocessingRuleInstanceResources.FailureRuleHasNoMatch,
                ReprocessingFailureCategory.IntervalNotValid =>
                    EntityAnalysisModelReprocessingRuleInstanceResources.FailureIntervalNotValid,
                _ => null
            };

            return key is null ? null : strings[key].Value;
        }

        private async Task<ConflictException> ConflictAsync(int requestedRuleId, ReprocessingRunActiveException ex,
            CancellationToken token)
        {
            if (ex.EntityAnalysisModelReprocessingRuleId == requestedRuleId)
            {
                return new ConflictException(
                    strings[EntityAnalysisModelReprocessingRuleInstanceResources.AlreadyHasActiveInstance], ex);
            }

            var blocking = await ruleRepository.GetByIdAsync(ex.EntityAnalysisModelReprocessingRuleId, token)
                .ConfigureAwait(false);

            return new ConflictException(blocking?.Name is { } name
                    ? string.Format(
                        strings[EntityAnalysisModelReprocessingRuleInstanceResources.ModelAlreadyHasActiveInstance],
                        name)
                    : strings[
                        EntityAnalysisModelReprocessingRuleInstanceResources.ModelAlreadyHasActiveInstanceUnnamed],
                ex);
        }

        private void EnsurePermitted(string op)
        {
            EnsurePermitted(op, permissions);
        }

        private void EnsurePermitted(string op, int[] required)
        {
            if (permissionValidation.Validate(required))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", required)}]");
            }

            throw new ForbiddenException(
                strings[EntityAnalysisModelReprocessingRuleInstanceResources.PermissionDenied], required);
        }
    }
}