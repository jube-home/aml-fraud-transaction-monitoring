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
using Jube.Data.Helpers.Exceptions;
using Jube.Case.Outbound;
using Jube.Data.Context;
using Jube.Data.Naming;
using Jube.Data.Repository;
using Jube.Dto.Repository.EntityAnalysisModelReleaseHook;
using Jube.Dto.Validation;
using Jube.Resources;
using Jube.Service.Agent;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Exceptions.Repository.EntityAnalysisModelReleaseHook;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.EntityAnalysisModelReleaseHook;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.EntityAnalysisModelReleaseHook
{
    public sealed class EntityAnalysisModelReleaseHookService
    {
        private const string Area = "EntityAnalysisModelReleaseHook";
        private static readonly int[] permissions = [69];
        private readonly ILog auditLog;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly EntityAnalysisModelReleaseHookRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly EntityAnalysisModelReleaseHookDtoValidator validator;

        private EntityAnalysisModelReleaseHookService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, OutboundHostPolicy outboundPolicy)
        {
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            repository = new EntityAnalysisModelReleaseHookRepository(dbContext, userName);
            validator = new EntityAnalysisModelReleaseHookDtoValidator(repository, strings, outboundPolicy,
                tenantRegistryId);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<EntityAnalysisModelReleaseHookService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), dynamicEnvironment, token);
        }

        internal static async Task<EntityAnalysisModelReleaseHookService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, ILog auditLog, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(EntityAnalysisModelReleaseHookResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"{Area}.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityAnalysisModelReleaseHookResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"{Area}.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityAnalysisModelReleaseHookResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EntityAnalysisModelReleaseHookService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings,
                OutboundHostPolicy.From(dynamicEnvironment));
        }

        [Description("Lists every Model release hook visible to the caller's tenant.")]
        [ServiceOperation("EntityAnalysisModelReleaseHookList", OperationKind.Read, Idempotent = true)]
        public async Task<List<EntityAnalysisModelReleaseHookDto>> GetAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"{Area}.List");

                var dtos = EntityAnalysisModelReleaseHookMapper.ToDto(await repository.GetAsync(token)
                    .ConfigureAwait(false));
                op.Rows(dtos.Count);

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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"{Area}.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the release hooks of a Model, visible to the caller's tenant.")]
        [ServiceOperation("EntityAnalysisModelReleaseHookGetByEntityAnalysisModelId", OperationKind.Read,
            Idempotent = true)]
        public async Task<List<EntityAnalysisModelReleaseHookDto>> GetByEntityAnalysisModelIdAsync(
            [Description("Server-assigned identifier of the Model to list release hooks for.")]
            int entityAnalysisModelId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "ListByEntityAnalysisModelId", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted($"{Area}.ListByEntityAnalysisModelId");

                var dtos = EntityAnalysisModelReleaseHookMapper.ToDto(await repository
                    .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token: token)
                    .ConfigureAwait(false));
                op.Rows(dtos.Count);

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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"{Area}.ListByEntityAnalysisModelId: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns a single Model release hook by Id, or null if it doesn't exist or isn't " +
                     "visible to the caller's tenant.")]
        [ServiceOperation("EntityAnalysisModelReleaseHookGet", OperationKind.Read, Idempotent = true)]
        public async Task<EntityAnalysisModelReleaseHookDto?> GetByIdAsync(
            [Description("Server-assigned identifier of the release hook.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Get", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"{Area}.Get");

                return EntityAnalysisModelReleaseHookMapper.ToDto(await repository.GetByIdAsync(id, token)
                    .ConfigureAwait(false));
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
                log.Error($"{Area}.Get: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Creates a Model release hook: the web hook called to release, or refuse, a payment held on a " +
                     "transaction of the Model, chosen by a field of the payload of the held transaction. It is " +
                     "used only once a checker has approved it. The credential is never stored; the name of an " +
                     "environment variable is.")]
        [ServiceOperation("EntityAnalysisModelReleaseHookCreate", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelReleaseHookDto> InsertAsync(EntityAnalysisModelReleaseHookDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Insert", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted($"{Area}.Insert");
                EscapeTokens(model);

                await ValidateOrThrowAsync(model, "Insert", token).ConfigureAwait(false);

                var saved = await repository
                    .InsertAsync(EntityAnalysisModelReleaseHookMapper.ToPoco(model), token).ConfigureAwait(false);
                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info($"{Area}.Insert: created Id={saved.Id} user={userName}");
                }

                return EntityAnalysisModelReleaseHookMapper.ToDto(saved);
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
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"{Area}.Insert: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Validates a Model release hook without saving it, running every check a create " +
                     "(Id 0) or an update (any other Id) would run, and returns each failure. Nothing is stored.")]
        [ServiceOperation("EntityAnalysisModelReleaseHookValidate", OperationKind.Read, Idempotent = true)]
        public async Task<ValidationResultDto> ValidateAsync(
            [Description("The Model release hook to validate.")]
            EntityAnalysisModelReleaseHookDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Validate", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted($"{Area}.Validate");
                EscapeTokens(model);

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
                log.Error($"{Area}.Validate: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Updates an existing Model release hook. The row must exist, be unlocked and be visible to " +
                     "the caller's tenant. The change is used only once approved.")]
        [ServiceOperation("EntityAnalysisModelReleaseHookUpdate", OperationKind.Write, Idempotent = true)]
        public async Task<EntityAnalysisModelReleaseHookDto> UpdateAsync(EntityAnalysisModelReleaseHookDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Update", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted($"{Area}.Update");
                EscapeTokens(model);

                if (model.EntityAnalysisModelId <= 0)
                {
                    throw ModelNotFound();
                }

                var existing = await repository.GetByIdAsync(model.Id, token).ConfigureAwait(false);

                if (existing == null)
                {
                    throw new KeyNotFoundException();
                }

                if (model.EntityAnalysisModelId != existing.EntityAnalysisModelId)
                {
                    throw ModelNotFound();
                }

                await ValidateOrThrowAsync(model, "Update", token).ConfigureAwait(false);

                var saved = await repository.UpdateAsync(EntityAnalysisModelReleaseHookMapper.ToPoco(model), token)
                    .ConfigureAwait(false);
                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info($"{Area}.Update: Id={saved.Id} version={saved.Version} user={userName}");
                }

                return EntityAnalysisModelReleaseHookMapper.ToDto(saved);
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
            catch (KeyNotFoundException)
            {
                op.Outcome("not_found");

                throw new NotFoundException(strings[EntityAnalysisModelReleaseHookResources.NotFound]);
            }
            catch (VersionConflictException)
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
                log.Error($"{Area}.Update: unexpected failure id={model?.Id} user={userName}", ex);
                throw;
            }
        }

        [Description("Soft-deletes a Model release hook that is not locked. The hook stays in use until the " +
                     "deletion is approved.")]
        [ServiceOperation("EntityAnalysisModelReleaseHookDelete", OperationKind.Delete, Idempotent = true,
            Destructive = true)]
        public async Task DeleteAsync(
            [Description("Server-assigned identifier of the release hook to delete.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Delete", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"{Area}.Delete");

                await repository.DeleteAsync(id, token).ConfigureAwait(false);
                op.Entity(id);
                op.Deleted();

                if (log.IsInfoEnabled)
                {
                    log.Info($"{Area}.Delete: soft-deleted Id={id} user={userName}");
                }
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (KeyNotFoundException)
            {
                op.Outcome("not_found");

                throw new NotFoundException(strings[EntityAnalysisModelReleaseHookResources.NotFound]);
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"{Area}.Delete: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Resubmits a rejected Model release hook for approval again, unchanged.")]
        [ServiceOperation("EntityAnalysisModelReleaseHookResubmit", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelReleaseHookDto> ResubmitAsync(
            [Description("Server-assigned identifier of the release hook.")]
            int id,
            [Description("Optional note explaining why it is resubmitted.")]
            string? note = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Resubmit", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"{Area}.Resubmit");

                var saved = await repository.ResubmitAsync(id, note, token: token).ConfigureAwait(false);
                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info($"{Area}.Resubmit: Id={saved.Id} version={saved.Version} user={userName}");
                }

                return EntityAnalysisModelReleaseHookMapper.ToDto(saved);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (KeyNotFoundException)
            {
                op.Outcome("not_found");

                throw new NotFoundException(strings[EntityAnalysisModelReleaseHookResources.NotFound]);
            }
            catch (InvalidOperationException ex)
            {
                op.Outcome("refused");

                throw new ApprovalRefusedException(ex.Message, [ex.Message]);
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"{Area}.Resubmit: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Retracts a rejected Model release hook, restoring its last approved version.")]
        [ServiceOperation("EntityAnalysisModelReleaseHookRetract", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelReleaseHookDto> RetractAsync(
            [Description("Server-assigned identifier of the release hook.")]
            int id,
            [Description("Optional note explaining why it is retracted.")]
            string? note = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start(Area, "Retract", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"{Area}.Retract");

                var saved = await repository.RetractAsync(id, note, token: token).ConfigureAwait(false);
                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info($"{Area}.Retract: Id={saved.Id} version={saved.Version} user={userName}");
                }

                return EntityAnalysisModelReleaseHookMapper.ToDto(saved);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (KeyNotFoundException)
            {
                op.Outcome("not_found");

                throw new NotFoundException(strings[EntityAnalysisModelReleaseHookResources.NotFound]);
            }
            catch (InvalidOperationException ex)
            {
                op.Outcome("refused");

                throw new ApprovalRefusedException(ex.Message, [ex.Message]);
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"{Area}.Retract: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        private DtoValidationException ModelNotFound()
        {
            return new DtoValidationException(new FluentValidation.Results.ValidationResult([
                new FluentValidation.Results.ValidationFailure(
                    nameof(EntityAnalysisModelReleaseHookDto.EntityAnalysisModelId),
                    strings[EntityAnalysisModelReleaseHookResources.ModelNotFound])
                {
                    ErrorCode = "EntityAnalysisModelIdInvalid"
                }
            ]));
        }

        private async Task ValidateOrThrowAsync(EntityAnalysisModelReleaseHookDto model, string operation,
            CancellationToken token)
        {
            var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

            if (results.IsValid)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{Area}.{operation}: validation failed user={userName} " +
                         $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
            }

            throw new DtoValidationException(results);
        }

        private static void EscapeTokens(EntityAnalysisModelReleaseHookDto model)
        {
            if (model.SourceField != null)
            {
                model.SourceField = TokenName.Escape(model.SourceField);
            }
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

            throw new ForbiddenException(strings[EntityAnalysisModelReleaseHookResources.PermissionDenied],
                permissions);
        }
    }
}