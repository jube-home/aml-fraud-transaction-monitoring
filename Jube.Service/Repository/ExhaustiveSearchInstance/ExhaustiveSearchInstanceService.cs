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

using FluentValidation.Results;
using Jube.BackgroundJobs;
using Jube.Data.Helpers.Exceptions;
using System.ComponentModel;
using Jube.Data.Context;
using Jube.Data.Naming;
using Jube.Data.Repository;
using Jube.Dto.ExhaustiveSearchInstance;
using Jube.Dto.Filter;
using Jube.Dto.Validation;
using Jube.Parser.Dependency.Models;
using Jube.Resources;
using Jube.Service.Agent;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.ExhaustiveSearchInstance;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Observability;
using Jube.Service.Query.JobAwait;
using Jube.Service.Repository.ExhaustiveSearchInstance.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations;
using Jube.Validations.Dependency;
using Jube.Validations.ExhaustiveSearchInstance;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ExhaustiveSearchInstance
{
    using ExhaustiveSearchInstancePoco = Data.Poco.ExhaustiveSearchInstance;

    public sealed class ExhaustiveSearchInstanceService
    {
        private const int MaxListTake = 200;
        private static readonly int[] listPermissions = [16];
        private static readonly int[] readPermissions = [16];
        private static readonly int[] writePermissions = [16];
        private readonly ILog auditLog;
        private readonly ModelEntityDeleteValidator deleteValidator;
        private readonly ExhaustiveFilterFields filterFields;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly ExhaustiveSearchInstanceRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly ExhaustiveSearchInstanceDtoValidator validator;

        private ExhaustiveSearchInstanceService(DbContext dbContext, string userName,
            int tenantRegistryId, PermissionValidation permissionValidation, ILog log, ILog auditLog,
            IServiceChangeBus serviceChangeBus, IStringLocalizer strings, IStringLocalizer dependencyStrings)
        {
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            repository = new ExhaustiveSearchInstanceRepository(dbContext, userName);
            filterFields = new ExhaustiveFilterFields(dbContext, tenantRegistryId);

            validator = new ExhaustiveSearchInstanceDtoValidator(repository, strings,
                new ExhaustiveInstanceDatasetRepository(dbContext, tenantRegistryId));

            deleteValidator = new ModelEntityDeleteValidator(dbContext, tenantRegistryId, userName,
                dependencyStrings);
        }

        public static IReadOnlyList<int> ListPermissions => listPermissions;
        public static IReadOnlyList<int> ReadPermissions => readPermissions;
        public static IReadOnlyList<int> WritePermissions => writePermissions;

        public static Task<ExhaustiveSearchInstanceService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ExhaustiveSearchInstanceService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ExhaustiveSearchInstanceResources));
            var dependencyStrings = stringLocalizerFactory.Create(typeof(ModelDependencyResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ExhaustiveSearchInstance.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ExhaustiveSearchInstanceResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ExhaustiveSearchInstance.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ExhaustiveSearchInstanceResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ExhaustiveSearchInstanceService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings, dependencyStrings);
        }

        [Description("Lists every Exhaustive Adaptation visible to the calling user's tenant. Unbounded -- " +
                     "intended for the administrative page, not for agent tooling (use the bounded list " +
                     "operation instead).")]
        public async Task<List<ExhaustiveSearchInstanceDto>> GetAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "List", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.List: entry user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "ExhaustiveSearchInstance.List");

                var dtos = ExhaustiveSearchInstanceMapper.ToDto(await repository.GetAsync(token)
                    .ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"ExhaustiveSearchInstance.List: {dtos.Count} rows user={userName}");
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
                    log.Debug($"ExhaustiveSearchInstance.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ExhaustiveSearchInstance.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists Exhaustive Adaptations belonging to the given Model, ordered by Id, scoped to the " +
                     "calling user's tenant.")]
        [ServiceOperation("ExhaustiveSearchInstanceGetByEntityAnalysisModelId", OperationKind.Read,
            Idempotent = true)]
        public async Task<List<ExhaustiveSearchInstanceDto>> GetByEntityAnalysisModelIdAsync(
            [Description("Numeric identifier of the parent Model.")]
            int entityAnalysisModelId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "ListByEntityAnalysisModelId",
                userName, tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"ExhaustiveSearchInstance.ListByEntityAnalysisModelId: entry entityAnalysisModelId={entityAnalysisModelId} user={userName}");
            }

            try
            {
                EnsurePermitted(readPermissions, "ExhaustiveSearchInstance.ListByEntityAnalysisModelId");

                var dtos = ExhaustiveSearchInstanceMapper.ToDto(await repository
                    .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token: token)
                    .ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"ExhaustiveSearchInstance.ListByEntityAnalysisModelId: {dtos.Count} rows entityAnalysisModelId={entityAnalysisModelId} user={userName}");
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
                        $"ExhaustiveSearchInstance.ListByEntityAnalysisModelId: cancelled entityAnalysisModelId={entityAnalysisModelId} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"ExhaustiveSearchInstance.ListByEntityAnalysisModelId: unexpected failure entityAnalysisModelId={entityAnalysisModelId} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Returns one Exhaustive Adaptation by its numeric identifier, scoped to the calling " +
                     "user's tenant. Returns null when the row does not exist or is not visible to the caller. " +
                     "To wait for training, pass waitSeconds: the call then answers when the StatusId is final " +
                     "(16 Finished, 17 Finished no class available, 19 Stopped) or when the wait is over, " +
                     "whichever is first, so there is no need to read it again and again. Training can take " +
                     "many minutes; an Adaptation returned with another StatusId is still training, not failed.")]
        [ServiceOperation("ExhaustiveSearchInstanceGet", OperationKind.Read, Idempotent = true)]
        public async Task<ExhaustiveSearchInstanceDto?> GetByIdAsync(
            [Description("Numeric identifier of the Exhaustive Adaptation.")]
            int id,
            [Description("How many seconds to wait for training to reach a final StatusId before answering; 0, the " +
                         "default, answers at once. At most 150.")]
            int waitSeconds = 0,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "Get", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.Get: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(readPermissions, "ExhaustiveSearchInstance.Get");

                var exhaustiveSearchInstance = await JobAwaiter.WaitAsync(
                        read => repository.GetByIdAsync(id, read),
                        instance => instance is null || instance.StatusId is 16 or 17 or 19, waitSeconds, token)
                    .ConfigureAwait(false);

                if (exhaustiveSearchInstance == null)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"ExhaustiveSearchInstance.Get: id={id} not found or not visible to tenant user={userName}");
                    }

                    return null;
                }

                op.Entity(exhaustiveSearchInstance.Id);

                return ExhaustiveSearchInstanceMapper.ToDto(exhaustiveSearchInstance);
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
                    log.Debug($"ExhaustiveSearchInstance.Get: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ExhaustiveSearchInstance.Get: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Returns one Exhaustive Adaptation by its Guid, scoped to the calling " +
                     "user's tenant. Returns null when the row does not exist or is not visible to the caller.")]
        [ServiceOperation("ExhaustiveSearchInstanceGetByGuid", OperationKind.Read, Idempotent = true)]
        public async Task<ExhaustiveSearchInstanceDto?> GetByGuidAsync(
            [Description("Globally-addressable Guid of the Exhaustive Adaptation.")]
            Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "GetByGuid", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.GetByGuid: entry guid={guid} user={userName}");
            }

            try
            {
                EnsurePermitted(readPermissions, "ExhaustiveSearchInstance.GetByGuid");
                var exhaustiveSearchInstance = await repository.GetByGuidAsync(guid, token).ConfigureAwait(false);

                if (exhaustiveSearchInstance == null)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"ExhaustiveSearchInstance.GetByGuid: guid={guid} not found or not visible to tenant user={userName}");
                    }

                    return null;
                }

                op.Entity(exhaustiveSearchInstance.Id);

                return ExhaustiveSearchInstanceMapper.ToDto(exhaustiveSearchInstance);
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
                    log.Debug($"ExhaustiveSearchInstance.GetByGuid: cancelled guid={guid} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ExhaustiveSearchInstance.GetByGuid: unexpected failure guid={guid} user={userName}", ex);
                throw;
            }
        }

        [Description("Lists Exhaustive Adaptations for the caller's tenant, ordered by id, capped at 'take' " +
                     "rows (max 200). If 'more' is true, call again with 'afterId' set to the last returned Id " +
                     "to continue.")]
        [ServiceOperation("ExhaustiveSearchInstanceList", OperationKind.Read, Idempotent = true)]
        public async Task<PagedResult<ExhaustiveSearchInstanceDto>> ListAsync(
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "ListPaged", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"ExhaustiveSearchInstance.ListPaged: entry take={clampedTake} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "ExhaustiveSearchInstance.ListPaged");

                var ordered = (await repository.GetAsync(token).ConfigureAwait(false))
                    .OrderBy(o => o.Id)
                    .Where(w => !afterId.HasValue || w.Id > afterId.Value)
                    .ToList();

                var page = ordered.Take(clampedTake).ToList();

                op.Rows(page.Count);

                return new PagedResult<ExhaustiveSearchInstanceDto>(ExhaustiveSearchInstanceMapper.ToDto(page));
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
                    log.Debug($"ExhaustiveSearchInstance.ListPaged: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ExhaustiveSearchInstance.ListPaged: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the fields a query builder JSON filter over Exhaustive Search " +
                     "Instances may use, with each field's type, the operators allowed for it " +
                     "and what it means. Use them as rule ids in ExhaustiveSearchInstanceFilter " +
                     "and ExhaustiveSearchInstanceCount.")]
        [ServiceOperation("ExhaustiveSearchInstanceFilterFields", OperationKind.Read, Idempotent = true)]
        public async Task<List<FilterFieldDto>> FilterFieldsAsync(
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "FilterFields", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.FilterFields: entry user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "ExhaustiveSearchInstance.FilterFields");
                await Task.CompletedTask.ConfigureAwait(false);
                var result = DtoFilter.Fields<ExhaustiveSearchInstanceDto>();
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
                log.Error($"ExhaustiveSearchInstance.FilterFields: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns the Exhaustive Search Instances in the caller's tenant matching " +
                     "query builder JSON (the same format as the rule builder, over the fields " +
                     "from ExhaustiveSearchInstanceFilterFields), ordered by id and capped at " +
                     "'take' rows (max 200). If 'more' is true, call again with 'afterId' set " +
                     "to the last returned Id to continue. Invalid JSON is not an error: Valid " +
                     "is false and Errors gives each problem with its JSON path.")]
        [ServiceOperation("ExhaustiveSearchInstanceFilter", OperationKind.Read, Idempotent = true)]
        public async Task<FilterResultDto<ExhaustiveSearchInstanceDto>> FilterAsync(
            [Description(
                "Query builder JSON selecting the Exhaustive Search Instances, using the fields from ExhaustiveSearchInstanceFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "Filter", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.Filter: entry take={take} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "ExhaustiveSearchInstance.Filter");
                var rows = ExhaustiveSearchInstanceMapper.ToDto(await repository.GetAsync(token).ConfigureAwait(false));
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
                log.Error($"ExhaustiveSearchInstance.Filter: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Counts the Exhaustive Search Instances in the caller's tenant matching " +
                     "query builder JSON (over the fields from " +
                     "ExhaustiveSearchInstanceFilterFields; empty counts all), optionally " +
                     "broken down by the values of one field. Invalid JSON is not an error: " +
                     "Valid is false and Errors gives each problem with its JSON path.")]
        [ServiceOperation("ExhaustiveSearchInstanceCount", OperationKind.Read, Idempotent = true)]
        public async Task<FilterCountResultDto> CountAsync(
            [Description(
                "Query builder JSON selecting the Exhaustive Search Instances, using the fields from ExhaustiveSearchInstanceFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description(
                "A field from ExhaustiveSearchInstanceFilterFields to count the matching rows by, e.g. Active; empty for a single total.")]
            string? groupBy = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "Count", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.Count: entry groupBy={groupBy} user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "ExhaustiveSearchInstance.Count");
                var rows = ExhaustiveSearchInstanceMapper.ToDto(await repository.GetAsync(token).ConfigureAwait(false));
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
                log.Error($"ExhaustiveSearchInstance.Count: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Registers a new Exhaustive Adaptation under a Model in the caller's tenant, initially in " +
                     "status Awaiting Server, ready to be picked up for training by the background engine. Not " +
                     "idempotent -- calling twice creates two rows. To define the positive class by a filter, " +
                     "supply FilterJson with Filter true.")]
        [ServiceOperation("ExhaustiveSearchInstanceCreate", OperationKind.Write, Idempotent = false)]
        public async Task<ExhaustiveSearchInstanceDto> InsertAsync(
            [Description("The Exhaustive Adaptation to create.")]
            ExhaustiveSearchInstanceDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "Create", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.Create: entry user={userName} name={model?.Name}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                model.Id = 0;
                EnsurePermitted(writePermissions, "ExhaustiveSearchInstance.Create");
                EscapeTokens(model);

                var results = await ValidateWithFilterAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"ExhaustiveSearchInstance.Create: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var saved = await repository
                    .InsertAsync(ExhaustiveSearchInstanceMapper.ToPoco(model), token)
                    .ConfigureAwait(false);

                JobWakeSignal.Signal(JobWakeNames.ExhaustiveTraining);

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"ExhaustiveSearchInstance.Create: created Id={saved.Id} name={saved.Name} " +
                        $"user={userName}");
                }

                return ExhaustiveSearchInstanceMapper.ToDto(saved);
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

                if (log.IsDebugEnabled)
                {
                    log.Debug($"ExhaustiveSearchInstance.Create: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"ExhaustiveSearchInstance.Create: unexpected failure user={userName} " +
                          $"name={model?.Name}", ex);

                throw;
            }
        }

        [Description("Validates an Exhaustive Search Instance without saving it, running every check a create " +
                     "(Id 0) or an update (any other Id) would run, and returns each failure. Nothing is " +
                     "stored or changed.")]
        [ServiceOperation("ExhaustiveSearchInstanceValidate", OperationKind.Read, Idempotent = true)]
        public async Task<ValidationResultDto> ValidateAsync(
            [Description("The Exhaustive Search Instance to validate.")]
            ExhaustiveSearchInstanceDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "Validate", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.Validate: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(writePermissions, "ExhaustiveSearchInstance.Validate");
                EscapeTokens(model);

                var results = await ValidateWithFilterAsync(model, token).ConfigureAwait(false);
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
                log.Error($"ExhaustiveSearchInstance.Validate: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Updates an existing Exhaustive Adaptation in the caller's tenant, identified by its Id. " +
                     "Only possible while its training StatusId is still 'Awaiting Server' (0) -- once picked " +
                     "up for training the row can no longer be updated. Idempotent -- repeating the same " +
                     "update has no further effect beyond incrementing Version.")]
        [ServiceOperation("ExhaustiveSearchInstanceUpdate", OperationKind.Write, Idempotent = true)]
        public async Task<ExhaustiveSearchInstanceDto> UpdateAsync(
            [Description("The Exhaustive Adaptation to update. Id selects the row; identity/tenant/audit/" +
                         "training-status fields, FilterSql and FilterTokens are server-owned and ignored. " +
                         "Supply FilterJson to change the filter.")]
            ExhaustiveSearchInstanceDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "Update", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.Update: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(writePermissions, "ExhaustiveSearchInstance.Update");
                EscapeTokens(model);

                var results = await ValidateWithFilterAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"ExhaustiveSearchInstance.Update: validation failed id={model.Id} " +
                                 $"user={userName} props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                ExhaustiveSearchInstancePoco saved;

                try
                {
                    saved = await repository
                        .UpdateAsync(ExhaustiveSearchInstanceMapper.ToPoco(model), token)
                        .ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"ExhaustiveSearchInstance.Update: id={model.Id} not found, locked, deleted, already " +
                            $"picked up for training, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException("The Exhaustive Adaptation was not found.", ex);
                }

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"ExhaustiveSearchInstance.Update: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return ExhaustiveSearchInstanceMapper.ToDto(saved);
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
                op.Outcome("notfound");
                throw;
            }
            catch (VersionConflictException)
            {
                op.Outcome("conflict");
                throw;
            }

            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"ExhaustiveSearchInstance.Update: cancelled id={model?.Id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"ExhaustiveSearchInstance.Update: unexpected failure id={model?.Id} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Sets whether an Exhaustive Adaptation is Active, in the caller's tenant, identified by " +
                     "its Id. Unlike Update, this is not blocked once training has started or completed -- " +
                     "Active governs whether the instance's promoted model is live, independent of its " +
                     "training configuration.")]
        [ServiceOperation("ExhaustiveSearchInstanceSetActive", OperationKind.Write, Idempotent = true)]
        public async Task<ExhaustiveSearchInstanceDto> SetActiveAsync(
            [Description("Id of the Exhaustive Adaptation.")]
            int id,
            [Description("The desired Active value.")]
            bool active,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "SetActive", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.SetActive: entry id={id} active={active} user={userName}");
            }

            try
            {
                EnsurePermitted(writePermissions, "ExhaustiveSearchInstance.SetActive");

                ExhaustiveSearchInstancePoco saved;

                try
                {
                    saved = await repository.SetActiveAsync(id, active, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"ExhaustiveSearchInstance.SetActive: id={id} not found, deleted, or not visible " +
                            $"to tenant user={userName}");
                    }

                    throw new NotFoundException("The Exhaustive Adaptation was not found.", ex);
                }

                op.Entity(saved.Id);
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"ExhaustiveSearchInstance.SetActive: Id={saved.Id} active={active} user={userName}");
                }

                return ExhaustiveSearchInstanceMapper.ToDto(saved);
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
                    log.Debug($"ExhaustiveSearchInstance.SetActive: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ExhaustiveSearchInstance.SetActive: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Sets the monitoring threshold of an Exhaustive Adaptation in the caller's tenant: the score at " +
                     "or above which its score counts as a breach. Null means 0.5. The change is a new version and " +
                     "reaches the engine only when approved.")]
        [ServiceOperation("ExhaustiveSearchInstanceSetMonitoringThreshold", OperationKind.Write, Idempotent = true)]
        public async Task<ExhaustiveSearchInstanceDto> SetMonitoringThresholdAsync(
            [Description("Id of the Exhaustive Adaptation.")]
            int id,
            [Description("The score at or above which the model's score counts as a breach; null means 0.5.")]
            double? monitoringThreshold,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "SetMonitoringThreshold", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.SetMonitoringThreshold: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(writePermissions, "ExhaustiveSearchInstance.SetMonitoringThreshold");

                if (monitoringThreshold is { } value && !double.IsFinite(value))
                {
                    throw new DtoValidationException(new ValidationResult(
                    [
                        new ValidationFailure(nameof(ExhaustiveSearchInstanceDto.MonitoringThreshold),
                            strings[ExhaustiveSearchInstanceResources.MonitoringThresholdInvalid])
                        {
                            ErrorCode = "MonitoringThresholdInvalid"
                        }
                    ]));
                }

                ExhaustiveSearchInstancePoco saved;

                try
                {
                    saved = await repository.SetMonitoringThresholdAsync(id, monitoringThreshold, userName, token)
                        .ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"ExhaustiveSearchInstance.SetMonitoringThreshold: id={id} not found, locked, deleted, " +
                            $"or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException("The Exhaustive Adaptation was not found.", ex);
                }

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"ExhaustiveSearchInstance.SetMonitoringThreshold: Id={saved.Id} " +
                        $"version->{saved.Version} user={userName}");
                }

                return ExhaustiveSearchInstanceMapper.ToDto(saved);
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
                op.Outcome("notfound");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"ExhaustiveSearchInstance.SetMonitoringThreshold: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"ExhaustiveSearchInstance.SetMonitoringThreshold: unexpected failure id={id} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Requests that an in-progress or queued training run for this Exhaustive Adaptation stop " +
                     "at the next safe checkpoint, identified by its Guid. A no-op (still returns success) when " +
                     "the Guid does not resolve to a visible, not-yet-stopped row -- see the migration report.")]
        [ServiceOperation("ExhaustiveSearchInstanceStop", OperationKind.Write, Idempotent = true)]
        public async Task StopAsync(
            [Description("Guid of the Exhaustive Adaptation to stop.")]
            Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "Stop", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.Stop: entry guid={guid} user={userName}");
            }

            try
            {
                EnsurePermitted(writePermissions, "ExhaustiveSearchInstance.Stop");

                await repository.StopAsync(guid, token).ConfigureAwait(false);

                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info($"ExhaustiveSearchInstance.Stop: requested stop guid={guid} user={userName}");
                }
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
                    log.Debug($"ExhaustiveSearchInstance.Stop: cancelled guid={guid} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ExhaustiveSearchInstance.Stop: unexpected failure guid={guid} user={userName}", ex);
                throw;
            }
        }

        [Description("Deletes an Exhaustive Adaptation in the caller's tenant by its Id. Reversible at the " +
                     "data level, but treat as destructive -- the Exhaustive Adaptation immediately stops " +
                     "being recalled on transaction invocation.")]
        [ServiceOperation("ExhaustiveSearchInstanceDelete", OperationKind.Delete, Idempotent = true,
            Destructive = true)]
        public async Task DeleteAsync(
            [Description("Numeric identifier of the Exhaustive Adaptation to delete.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "Delete", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.Delete: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(writePermissions, "ExhaustiveSearchInstance.Delete");

                try
                {
                    var existing = await repository.GetByIdAsync(id, token).ConfigureAwait(false);

                    if (existing != null)
                    {
                        var dependents = await deleteValidator
                            .ValidateAsync(
                                new ModelEntityDelete(ModelEntityKind.ExhaustiveAdaptation, id,
                                    existing.EntityAnalysisModelId),
                                token)
                            .ConfigureAwait(false);

                        if (!dependents.IsValid)
                        {
                            throw new DtoValidationException(dependents);
                        }
                    }

                    await repository.DeleteAsync(id, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"ExhaustiveSearchInstance.Delete: id={id} not found, locked, already deleted, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException("The Exhaustive Adaptation was not found.", ex);
                }

                op.Entity(id);
                op.Deleted();

                if (log.IsInfoEnabled)
                {
                    log.Info($"ExhaustiveSearchInstance.Delete: soft-deleted Id={id} user={userName}");
                }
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
                op.Outcome("notfound");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"ExhaustiveSearchInstance.Delete: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"ExhaustiveSearchInstance.Delete: unexpected failure id={id} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Resubmits a rejected Exhaustive Adaptation for approval again, unchanged, opening a " +
                     "fresh approval cycle without requiring an edit. Use after a rejection was explained and " +
                     "the maker still wants the same change (including a delete) approved.")]
        [ServiceOperation("ExhaustiveSearchInstanceResubmit", OperationKind.Write, Idempotent = false)]
        public async Task<ExhaustiveSearchInstanceDto> ResubmitAsync(
            [Description("Numeric identifier of the Exhaustive Adaptation to resubmit.")]
            int id,
            [Description("Optional note explaining why this is being resubmitted.")]
            string? note = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "Resubmit", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);
            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.Resubmit: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(writePermissions, "ExhaustiveSearchInstance.Resubmit");

                ExhaustiveSearchInstancePoco saved;
                try
                {
                    saved = await repository.ResubmitAsync(id, note, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    throw new NotFoundException("The Exhaustive Adaptation was not found.", ex);
                }
                catch (InvalidOperationException ex)
                {
                    throw Refused(ex.Message);
                }

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"ExhaustiveSearchInstance.Resubmit: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return ExhaustiveSearchInstanceMapper.ToDto(saved);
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
            catch (ApprovalRefusedException)
            {
                op.Outcome("refused");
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
                log.Error($"ExhaustiveSearchInstance.Resubmit: unexpected failure id={id} user={userName}",
                    ex);
                throw;
            }
        }

        [Description("Retracts a rejected Exhaustive Adaptation, restoring it to its last approved version " +
                     "(including undeleting it, if the rejected change was a delete) without opening a new " +
                     "approval cycle. Use when the maker agrees with the rejection and wants to abandon the " +
                     "change.")]
        [ServiceOperation("ExhaustiveSearchInstanceRetract", OperationKind.Write, Idempotent = false)]
        public async Task<ExhaustiveSearchInstanceDto> RetractAsync(
            [Description("Numeric identifier of the Exhaustive Adaptation to retract.")]
            int id,
            [Description("Optional note explaining why this is being retracted.")]
            string? note = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ExhaustiveSearchInstance", "Retract", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);
            if (log.IsDebugEnabled)
            {
                log.Debug($"ExhaustiveSearchInstance.Retract: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(writePermissions, "ExhaustiveSearchInstance.Retract");

                ExhaustiveSearchInstancePoco saved;
                try
                {
                    saved = await repository.RetractAsync(id, note, token: token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    throw new NotFoundException("The Exhaustive Adaptation was not found.", ex);
                }
                catch (InvalidOperationException ex)
                {
                    throw Refused(ex.Message);
                }

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"ExhaustiveSearchInstance.Retract: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return ExhaustiveSearchInstanceMapper.ToDto(saved);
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
            catch (ApprovalRefusedException)
            {
                op.Outcome("refused");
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
                log.Error($"ExhaustiveSearchInstance.Retract: unexpected failure id={id} user={userName}",
                    ex);
                throw;
            }
        }

        private static ApprovalRefusedException Refused(string message)
        {
            return new ApprovalRefusedException(message, [message]);
        }

        private static void EscapeTokens(ExhaustiveSearchInstanceDto model)
        {
            model.Name = TokenName.Escape(model.Name);
        }

        private async Task<ValidationResult> ValidateWithFilterAsync(ExhaustiveSearchInstanceDto model,
            CancellationToken token)
        {
            model.FilterSql = null;
            model.FilterTokens = null;

            ExhaustiveFilterCompilation? compilation = null;

            if (model.Filter && !string.IsNullOrWhiteSpace(model.FilterJson) &&
                JsonText.IsAcceptable(model.FilterJson))
            {
                var fields = await filterFields.ResolveAsync(model, token).ConfigureAwait(false);
                compilation = ExhaustiveFilterCompiler.Compile(model.FilterJson, fields);
                model.FilterSql = compilation.Sql;
                model.FilterTokens = compilation.Tokens;
            }

            var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

            switch (compilation?.Outcome)
            {
                case ExhaustiveFilterOutcome.Empty:
                    AddFilterFailure(results, ExhaustiveSearchInstanceResources.FilterJsonRequired,
                        "FilterJsonNotEmpty");
                    break;
                case ExhaustiveFilterOutcome.Refused:
                {
                    AddFilterFailure(results, ExhaustiveSearchInstanceResources.FilterJsonNotCompilable,
                        "FilterJsonNotCompilable");

                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"ExhaustiveSearchInstance.Filter: refused id={model.Id} user={userName} " +
                                 $"reason={compilation.Reason}");
                    }

                    break;
                }
                // ReSharper disable once RedundantCaseLabel
                case ExhaustiveFilterOutcome.Compiled:
                // ReSharper disable once RedundantCaseLabel
                case null:
                default:
                    break;
            }

            await ExhaustiveFilterSqlSchemaCheck.AppendAsync(results, model.FilterSql, token: token)
                .ConfigureAwait(false);
            ExhaustiveFilterFailures.Fold(results);

            return results;
        }

        private void AddFilterFailure(ValidationResult results, string resource, string code)
        {
            results.Errors.Add(new ValidationFailure(nameof(ExhaustiveSearchInstanceDto.FilterJson),
                strings[resource]) { ErrorCode = code });
        }

        private void EnsurePermitted(int[] specs, string op)
        {
            if (permissionValidation.Validate(specs))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", specs)}]");
            }

            throw new ForbiddenException(strings[ExhaustiveSearchInstanceResources.PermissionDenied], specs);
        }
    }
}