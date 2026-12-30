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

using Jube.Data.Helpers.Exceptions;
using System.ComponentModel;
using Jube.Data.Context;
using Jube.Data.Query;
using Jube.Data.Query.GetPendingEntityApprovalEntityIdsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.EntityAnalysisModel;
using Jube.Dto.Filter;
using Jube.Dto.Validation;
using Jube.Resources;
using Jube.Service.Agent;
using Jube.Service.Agent.Models;
using Jube.Service.EntityApproval;
using Jube.Service.Exceptions.EntityAnalysisModel;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.EntityAnalysisModel;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.EntityAnalysisModel
{
    using ModelPoco = Data.Poco.EntityAnalysisModel;
    using ModelRepository = EntityAnalysisModelRepository;

    public sealed class EntityAnalysisModelService
    {
        private const int MaxListTake = 200;

        private static readonly int[] listPermissions =
        [
            6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 37, 3, 4, 1, 40,
            5, 45, 46, 47, 48, 60, 73, 74, 97
        ];

        private static readonly int[] permissions = [6];
        private readonly EntityApprovalService approvalService;
        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly ModelRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly EntityAnalysisModelDtoValidator validator;

        private EntityAnalysisModelService(DbContext dbContext, string userName, int tenantRegistryId,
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
            repository = new ModelRepository(dbContext, userName);
            validator = new EntityAnalysisModelDtoValidator(repository, strings,
                new EntityAnalysisModelRequestXpathRepository(dbContext, userName),
                new GetPendingEntityApprovalEntityIdsQuery(dbContext, tenantRegistryId));
            approvalService = new EntityApprovalService(dbContext, userName, tenantRegistryId, permissionValidation,
                log, ApprovalRequirements.Defaults, serviceChangeBus);
        }

        private Task<bool> SettleAsync(int id, CancellationToken token)
        {
            return approvalService.ApproveWhenNoneRequiredAsync(EntityApprovalKind.EntityAnalysisModel, id, token);
        }

        public static IReadOnlyList<int> ListPermissions => listPermissions;
        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<EntityAnalysisModelService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<EntityAnalysisModelService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(EntityAnalysisModelResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("EntityAnalysisModel.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityAnalysisModelResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"EntityAnalysisModel.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityAnalysisModelResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EntityAnalysisModelService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists every Model visible to the calling user's tenant. Unbounded -- intended for the " +
                     "administrative Models page, not for agent tooling (use the bounded list operation instead).")]
        public async Task<List<EntityAnalysisModelDto>> GetAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModel.List: entry user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "EntityAnalysisModel.List");
                var dtos = EntityAnalysisModelMapper.ToDto(await repository.GetAsync(token).ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModel.List: {dtos.Count} rows user={userName}");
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
                    log.Debug($"EntityAnalysisModel.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModel.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns one Model by its numeric identifier, scoped to the calling user's tenant. Returns " +
                     "null when the model does not exist or is not visible to the caller.")]
        [ServiceOperation("EntityAnalysisModelGet", OperationKind.Read, Idempotent = true)]
        public async Task<EntityAnalysisModelDto?> GetByIdAsync(
            [Description("Numeric identifier of the model.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "Get", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModel.Get: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(permissions, "EntityAnalysisModel.Get");
                var entityAnalysisModel = await repository.GetByIdAsync(id, token).ConfigureAwait(false);

                if (entityAnalysisModel == null)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"EntityAnalysisModel.Get: id={id} not found or not visible to tenant user={userName}");
                    }

                    return null;
                }

                op.Entity(entityAnalysisModel.Id);

                return EntityAnalysisModelMapper.ToDto(entityAnalysisModel);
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
                    log.Debug($"EntityAnalysisModel.Get: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModel.Get: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Lists Models for the caller's tenant, ordered by id, capped at 'take' rows (max 200). If " +
                     "'more' is true, call again with 'afterId' set to the last returned Id to continue.")]
        [ServiceOperation("EntityAnalysisModelList", OperationKind.Read, Idempotent = true)]
        public async Task<PagedResult<EntityAnalysisModelDto>> ListAsync(
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "ListPaged", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModel.ListPaged: entry take={clampedTake} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "EntityAnalysisModel.ListPaged");

                var ordered = (await repository.GetAsync(token).ConfigureAwait(false))
                    .OrderBy(o => o.Id)
                    .Where(w => !afterId.HasValue || w.Id > afterId.Value)
                    .ToList();

                var page = ordered.Take(clampedTake).ToList();

                op.Rows(page.Count);

                return new PagedResult<EntityAnalysisModelDto>(
                    EntityAnalysisModelMapper.ToDto(page));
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
                    log.Debug($"EntityAnalysisModel.ListPaged: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModel.ListPaged: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the fields a query builder JSON filter over Entity Analysis Models " +
                     "may use, with each field's type, the operators allowed for it and what it " +
                     "means. Use them as rule ids in EntityAnalysisModelFilter and " +
                     "EntityAnalysisModelCount.")]
        [ServiceOperation("EntityAnalysisModelFilterFields", OperationKind.Read, Idempotent = true)]
        public async Task<List<FilterFieldDto>> FilterFieldsAsync(
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "FilterFields", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModel.FilterFields: entry user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "EntityAnalysisModel.FilterFields");
                await Task.CompletedTask.ConfigureAwait(false);
                var result = DtoFilter.Fields<EntityAnalysisModelDto>();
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
                log.Error($"EntityAnalysisModel.FilterFields: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns the Entity Analysis Models in the caller's tenant matching query " +
                     "builder JSON (the same format as the rule builder, over the fields from " +
                     "EntityAnalysisModelFilterFields), ordered by id and capped at 'take' rows " +
                     "(max 200). If 'more' is true, call again with 'afterId' set to the last " +
                     "returned Id to continue. Invalid JSON is not an error: Valid is false and " +
                     "Errors gives each problem with its JSON path.")]
        [ServiceOperation("EntityAnalysisModelFilter", OperationKind.Read, Idempotent = true)]
        public async Task<FilterResultDto<EntityAnalysisModelDto>> FilterAsync(
            [Description(
                "Query builder JSON selecting the Entity Analysis Models, using the fields from EntityAnalysisModelFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "Filter", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModel.Filter: entry take={take} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "EntityAnalysisModel.Filter");
                var rows = EntityAnalysisModelMapper.ToDto(await repository.GetAsync(token).ConfigureAwait(false));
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
                log.Error($"EntityAnalysisModel.Filter: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Counts the Entity Analysis Models in the caller's tenant matching query " +
                     "builder JSON (over the fields from EntityAnalysisModelFilterFields; empty " +
                     "counts all), optionally broken down by the values of one field. Invalid " +
                     "JSON is not an error: Valid is false and Errors gives each problem with " +
                     "its JSON path.")]
        [ServiceOperation("EntityAnalysisModelCount", OperationKind.Read, Idempotent = true)]
        public async Task<FilterCountResultDto> CountAsync(
            [Description(
                "Query builder JSON selecting the Entity Analysis Models, using the fields from EntityAnalysisModelFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description(
                "A field from EntityAnalysisModelFilterFields to count the matching rows by, e.g. Active; empty for a single total.")]
            string? groupBy = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "Count", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModel.Count: entry groupBy={groupBy} user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "EntityAnalysisModel.Count");
                var rows = EntityAnalysisModelMapper.ToDto(await repository.GetAsync(token).ConfigureAwait(false));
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
                log.Error($"EntityAnalysisModel.Count: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Creates a new Model in the caller's tenant. Not idempotent -- calling twice creates two rows.")]
        [ServiceOperation("EntityAnalysisModelCreate", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelDto> InsertAsync(
            [Description("The model to create.")] EntityAnalysisModelDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "Create", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModel.Create: entry user={userName} name={model?.Name}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(permissions, "EntityAnalysisModel.Create");

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"EntityAnalysisModel.Create: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var saved = await repository.InsertAsync(EntityAnalysisModelMapper.ToPoco(model), token)
                    .ConfigureAwait(false);

                await SettleAsync(saved.Id, token).ConfigureAwait(false);

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info($"EntityAnalysisModel.Create: created Id={saved.Id} name={saved.Name} user={userName}");
                }

                return EntityAnalysisModelMapper.ToDto(saved);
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
                    log.Debug($"EntityAnalysisModel.Create: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModel.Create: unexpected failure user={userName} name={model?.Name}", ex);
                throw;
            }
        }

        [Description("Validates an Entity Analysis Model without saving it, running every check a create (Id " +
                     "0) or an update (any other Id) would run, and returns each failure. Nothing is stored or " +
                     "changed.")]
        [ServiceOperation("EntityAnalysisModelValidate", OperationKind.Read, Idempotent = true)]
        public async Task<ValidationResultDto> ValidateAsync(
            [Description("The Entity Analysis Model to validate.")]
            EntityAnalysisModelDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "Validate", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModel.Validate: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(permissions, "EntityAnalysisModel.Validate");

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
                log.Error($"EntityAnalysisModel.Validate: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Updates an existing Model in the caller's tenant, identified by its Id. Idempotent -- " +
                     "repeating the same update has no further effect beyond incrementing Version.")]
        [ServiceOperation("EntityAnalysisModelUpdate", OperationKind.Write, Idempotent = true)]
        public async Task<EntityAnalysisModelDto> UpdateAsync(
            [Description(
                "The model to update. Id selects the row; identity/tenant/audit fields are server-owned and ignored.")]
            EntityAnalysisModelDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "Update", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModel.Update: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(permissions, "EntityAnalysisModel.Update");

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"EntityAnalysisModel.Update: validation failed id={model.Id} user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                ModelPoco saved;

                try
                {
                    var changed = EntityAnalysisModelMapper.ToPoco(model);

                    if (model.ApprovalRequirements == null)
                    {
                        changed.ApprovalRequirements = (await repository.GetByIdAsync(model.Id, token)
                            .ConfigureAwait(false))?.ApprovalRequirements;
                    }

                    saved = await repository.UpdateAsync(changed, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModel.Update: id={model.Id} not found, locked, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException(strings[EntityAnalysisModelResources.ModelNotFound], ex);
                }

                await SettleAsync(saved.Id, token).ConfigureAwait(false);

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info($"EntityAnalysisModel.Update: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return EntityAnalysisModelMapper.ToDto(saved);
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
                    log.Debug($"EntityAnalysisModel.Update: cancelled id={model?.Id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModel.Update: unexpected failure id={model?.Id} user={userName}", ex);
                throw;
            }
        }

        [Description("Soft-deletes a Model in the caller's tenant by its Id. Reversible at the data level, but " +
                     "treat as destructive -- the model immediately stops being usable via the API.")]
        [ServiceOperation("EntityAnalysisModelDelete", OperationKind.Delete, Idempotent = true, Destructive = true)]
        public async Task DeleteAsync(
            [Description("Numeric identifier of the model to delete.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "Delete", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModel.Delete: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(permissions, "EntityAnalysisModel.Delete");

                try
                {
                    await repository.DeleteAsync(id, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModel.Delete: id={id} not found, locked, already deleted, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException(strings[EntityAnalysisModelResources.ModelNotFound], ex);
                }

                await SettleAsync(id, token).ConfigureAwait(false);

                op.Entity(id);
                op.Deleted();

                if (log.IsInfoEnabled)
                {
                    log.Info($"EntityAnalysisModel.Delete: soft-deleted Id={id} user={userName}");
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
                    log.Debug($"EntityAnalysisModel.Delete: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModel.Delete: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Unlocks a locked Model in the caller's tenant by its Id so that it can be edited and " +
                     "deleted again. Fails as not found when the model is not locked. Recorded in the version " +
                     "history like an update. Calling it again on a Model that is no longer locked is refused, so " +
                     "it is not idempotent. The Model keeps whatever approval state it had.")]
        [ServiceOperation("EntityAnalysisModelUnlock", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelDto> UnlockAsync(
            [Description("Numeric identifier of the model to unlock.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "Unlock", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted(permissions, "EntityAnalysisModel.Unlock");

                ModelPoco saved;

                try
                {
                    saved = await repository.UnlockAsync(id, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModel.Unlock: id={id} not found, not locked, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException(strings[EntityAnalysisModelResources.ModelNotFound], ex);
                }

                await SettleAsync(saved.Id, token).ConfigureAwait(false);

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info($"EntityAnalysisModel.Unlock: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return EntityAnalysisModelMapper.ToDto(saved);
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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModel.Unlock: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Resubmits a rejected Model for approval again, unchanged, opening a fresh approval cycle " +
                     "without requiring an edit. Use after a rejection was explained and the maker still wants " +
                     "the same change (including a delete) approved.")]
        [ServiceOperation("EntityAnalysisModelResubmit", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelDto> ResubmitAsync(
            [Description("Numeric identifier of the Model to resubmit.")]
            int id,
            [Description("Optional note explaining why this is being resubmitted.")]
            string? note = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "Resubmit", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);
            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModel.Resubmit: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(permissions, "EntityAnalysisModel.Resubmit");

                ModelPoco saved;
                try
                {
                    saved = await repository.ResubmitAsync(id, note, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    throw new NotFoundException(strings[EntityAnalysisModelResources.ModelNotFound], ex);
                }
                catch (InvalidOperationException ex)
                {
                    throw Refused(ex.Message);
                }

                await SettleAsync(saved.Id, token).ConfigureAwait(false);

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info($"EntityAnalysisModel.Resubmit: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return EntityAnalysisModelMapper.ToDto(saved);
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
                log.Error($"EntityAnalysisModel.Resubmit: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Retracts a rejected Model, restoring it to its last approved version (including " +
                     "undeleting it, if the rejected change was a delete) without opening a new approval cycle. " +
                     "Use when the maker agrees with the rejection and wants to abandon the change.")]
        [ServiceOperation("EntityAnalysisModelRetract", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelDto> RetractAsync(
            [Description("Numeric identifier of the Model to retract.")]
            int id,
            [Description("Optional note explaining why this is being retracted.")]
            string? note = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModel", "Retract", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);
            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModel.Retract: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(permissions, "EntityAnalysisModel.Retract");

                ModelPoco saved;
                try
                {
                    saved = await repository.RetractAsync(id, note, token: token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    throw new NotFoundException(strings[EntityAnalysisModelResources.ModelNotFound], ex);
                }
                catch (InvalidOperationException ex)
                {
                    throw Refused(ex.Message);
                }

                await SettleAsync(saved.Id, token).ConfigureAwait(false);

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info($"EntityAnalysisModel.Retract: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return EntityAnalysisModelMapper.ToDto(saved);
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
                log.Error($"EntityAnalysisModel.Retract: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        private static ApprovalRefusedException Refused(string message)
        {
            return new ApprovalRefusedException(message, [message]);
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

            throw new ForbiddenException(strings[EntityAnalysisModelResources.PermissionDenied], specs);
        }
    }
}