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
using System.Globalization;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.EntityAnalysisModelListValue;
using Jube.Dto.Filter;
using Jube.Dto.Validation;
using Jube.Resources;
using Jube.Service.Agent;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.EntityAnalysisModelListValue;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Service.UploadScan;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;
using Jube.Validations.EntityAnalysisModelListValue;
using FluentValidation.Results;
using LinqToDB.Data;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.EntityAnalysisModelListValue
{
    using ListValuePoco = Data.Poco.EntityAnalysisModelListValue;

    public sealed class EntityAnalysisModelListValueService
    {
        private const int MaxListTake = 200;
        private const int MaxListValueLength = 512;
        private static readonly int[] permissions = [3];
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly EntityAnalysisModelListRepository parentRepository;
        private readonly PermissionValidation permissionValidation;
        private readonly EntityAnalysisModelListValueRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly EntityAnalysisModelListValueCsvFileUploadRepository uploadRepository;
        private readonly string userName;
        private readonly EntityAnalysisModelListValueDtoValidator validator;
        private UploadScanGuard uploadScanGuard;

        private EntityAnalysisModelListValueService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, IStringLocalizerFactory uploadScanLocalizers)
        {
            uploadScanGuard = UploadScanGuard.Create(uploadScanLocalizers, log);
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            repository = new EntityAnalysisModelListValueRepository(dbContext, userName);
            parentRepository = new EntityAnalysisModelListRepository(dbContext, tenantRegistryId);
            uploadRepository = new EntityAnalysisModelListValueCsvFileUploadRepository(dbContext, userName);

            validator = new EntityAnalysisModelListValueDtoValidator(new EntityAnalysisModelListRepository(dbContext,
                userName), repository, strings);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        internal EntityAnalysisModelListValueService WithUploadScanGate(IUploadScanGate gate,
            IStringLocalizerFactory stringLocalizerFactory)
        {
            uploadScanGuard = UploadScanGuard.Create(stringLocalizerFactory, log, gate);

            return this;
        }

        public static Task<EntityAnalysisModelListValueService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<EntityAnalysisModelListValueService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(EntityAnalysisModelListValueResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("EntityAnalysisModelListValue.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityAnalysisModelListValueResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"EntityAnalysisModelListValue.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityAnalysisModelListValueResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EntityAnalysisModelListValueService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings,
                stringLocalizerFactory);
        }

        [Description("Lists every List Value visible to the calling user's tenant. Unbounded -- intended for the " +
                     "administrative page, not for agent tooling (use the bounded list operation instead).")]
        public async Task<List<EntityAnalysisModelListValueDto>> GetAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "List", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelListValue.List: entry user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelListValue.List");

                var dtos = EntityAnalysisModelListValueMapper.ToDto(await repository.GetAsync(token)
                    .ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"EntityAnalysisModelListValue.List: {dtos.Count} rows user={userName}");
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
                    log.Debug($"EntityAnalysisModelListValue.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModelListValue.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the values belonging to the given List, ordered by Id, scoped to the calling user's " +
                     "tenant. Excludes soft-deleted values and values past their Delete Expiry Date.")]
        [ServiceOperation("EntityAnalysisModelListValueGetByEntityAnalysisModelListId", OperationKind.Read,
            Idempotent = true)]
        public async Task<List<EntityAnalysisModelListValueDto>> GetByEntityAnalysisModelListIdAsync(
            [Description("Numeric identifier of the parent List.")]
            int entityAnalysisModelListId,
            [Description("When true, also returns soft-deleted values, so a pending or rejected deletion stays " +
                         "visible until a checker decides it; values past their Delete Expiry Date stay excluded. " +
                         "Defaults to false.")]
            bool includeDeleted = false,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "ListByEntityAnalysisModelListId",
                userName, tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelListValue.ListByEntityAnalysisModelListId: entry entityAnalysisModelListId={entityAnalysisModelListId} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelListValue.ListByEntityAnalysisModelListId");

                var dtos = EntityAnalysisModelListValueMapper.ToDto(await repository
                    .GetByEntityAnalysisModelListIdOrderByIdAsync(entityAnalysisModelListId, includeDeleted, token)
                    .ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"EntityAnalysisModelListValue.ListByEntityAnalysisModelListId: {dtos.Count} rows entityAnalysisModelListId={entityAnalysisModelListId} user={userName}");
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
                        $"EntityAnalysisModelListValue.ListByEntityAnalysisModelListId: cancelled entityAnalysisModelListId={entityAnalysisModelListId} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"EntityAnalysisModelListValue.ListByEntityAnalysisModelListId: unexpected failure entityAnalysisModelListId={entityAnalysisModelListId} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Returns one List Value, scoped to the calling user's tenant. Note: the underlying query " +
                     "matches on the parent List's Id, not the value's own Id -- a pre-existing quirk carried " +
                     "forward from the legacy repository. Returns null when no matching row is visible to the " +
                     "caller.")]
        [ServiceOperation("EntityAnalysisModelListValueGet", OperationKind.Read, Idempotent = true)]
        public async Task<EntityAnalysisModelListValueDto?> GetByIdAsync(
            [Description("Numeric identifier matched against the value's parent List Id (see remarks).")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "Get", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelListValue.Get: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelListValue.Get");
                var listValue = await repository.GetByIdAsync(id, token).ConfigureAwait(false);

                if (listValue == null)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"EntityAnalysisModelListValue.Get: id={id} not found or not visible to tenant user={userName}");
                    }

                    return null;
                }

                op.Entity(listValue.Id);

                return EntityAnalysisModelListValueMapper.ToDto(listValue);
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
                    log.Debug($"EntityAnalysisModelListValue.Get: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModelListValue.Get: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Returns one List Value, scoped to the calling user's tenant. Note: the underlying query " +
                     "matches on the parent List's Id, not the value's own Id -- a pre-existing quirk carried " +
                     "forward from the legacy repository. Returns null when no matching row is visible to the " +
                     "caller.")]
        [ServiceOperation("EntityAnalysisModelListValueGetByGuid", OperationKind.Read, Idempotent = true)]
        public async Task<EntityAnalysisModelListValueDto?> GetByGuidAsync(
            [Description("Numeric identifier matched against the value's parent List Id (see remarks).")]
            Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "GetByGuid", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelListValue.GetByGuid: entry guid={guid} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelListValue.GetByGuid");
                var listValue = await repository.GetByGuidAsync(guid, token).ConfigureAwait(false);

                if (listValue == null)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"EntityAnalysisModelListValue.GetByGuid: guid={guid} not found or not visible to tenant user={userName}");
                    }

                    return null;
                }

                op.Entity(listValue.Id);

                return EntityAnalysisModelListValueMapper.ToDto(listValue);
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
                    log.Debug($"EntityAnalysisModelListValue.GetByGuid: cancelled guid={guid} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"EntityAnalysisModelListValue.GetByGuid: unexpected failure guid={guid} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Lists List Values for the caller's tenant, ordered by id, capped at 'take' rows (max 200). " +
                     "If 'more' is true, call again with 'afterId' set to the last returned Id to continue.")]
        [ServiceOperation("EntityAnalysisModelListValueList", OperationKind.Read, Idempotent = true)]
        public async Task<PagedResult<EntityAnalysisModelListValueDto>> ListAsync(
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "ListPaged", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelListValue.ListPaged: entry take={clampedTake} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelListValue.ListPaged");

                var ordered = (await repository.GetAsync(token).ConfigureAwait(false))
                    .OrderBy(o => o.Id)
                    .Where(w => !afterId.HasValue || w.Id > afterId.Value)
                    .ToList();

                var page = ordered.Take(clampedTake).ToList();

                op.Rows(page.Count);

                return new PagedResult<EntityAnalysisModelListValueDto>(
                    EntityAnalysisModelListValueMapper.ToDto(page));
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
                    log.Debug($"EntityAnalysisModelListValue.ListPaged: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModelListValue.ListPaged: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the fields a query builder JSON filter over List Values may use, " +
                     "with each field's type, the operators allowed for it and what it means. " +
                     "Use them as rule ids in EntityAnalysisModelListValueFilter and " +
                     "EntityAnalysisModelListValueCount.")]
        [ServiceOperation("EntityAnalysisModelListValueFilterFields", OperationKind.Read, Idempotent = true)]
        public async Task<List<FilterFieldDto>> FilterFieldsAsync(
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "FilterFields", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelListValue.FilterFields: entry user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelListValue.FilterFields");
                await Task.CompletedTask.ConfigureAwait(false);
                var result = DtoFilter.Fields<EntityAnalysisModelListValueDto>();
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
                log.Error($"EntityAnalysisModelListValue.FilterFields: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns the List Values in the caller's tenant matching query builder " +
                     "JSON (the same format as the rule builder, over the fields from " +
                     "EntityAnalysisModelListValueFilterFields), ordered by id and capped at " +
                     "'take' rows (max 200). If 'more' is true, call again with 'afterId' set " +
                     "to the last returned Id to continue. Invalid JSON is not an error: Valid " +
                     "is false and Errors gives each problem with its JSON path.")]
        [ServiceOperation("EntityAnalysisModelListValueFilter", OperationKind.Read, Idempotent = true)]
        public async Task<FilterResultDto<EntityAnalysisModelListValueDto>> FilterAsync(
            [Description(
                "Query builder JSON selecting the List Values, using the fields from EntityAnalysisModelListValueFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "Filter", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelListValue.Filter: entry take={take} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelListValue.Filter");

                var rows = EntityAnalysisModelListValueMapper.ToDto(await repository.GetAsync(token)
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
                log.Error($"EntityAnalysisModelListValue.Filter: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Counts the List Values in the caller's tenant matching query builder JSON " +
                     "(over the fields from EntityAnalysisModelListValueFilterFields; empty " +
                     "counts all), optionally broken down by the values of one field. Invalid " +
                     "JSON is not an error: Valid is false and Errors gives each problem with " +
                     "its JSON path.")]
        [ServiceOperation("EntityAnalysisModelListValueCount", OperationKind.Read, Idempotent = true)]
        public async Task<FilterCountResultDto> CountAsync(
            [Description(
                "Query builder JSON selecting the List Values, using the fields from EntityAnalysisModelListValueFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description(
                "A field from EntityAnalysisModelListValueFilterFields to count the matching rows by, e.g. Active; empty for a single total.")]
            string? groupBy = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "Count", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelListValue.Count: entry groupBy={groupBy} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelListValue.Count");

                var rows = EntityAnalysisModelListValueMapper.ToDto(await repository.GetAsync(token)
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
                log.Error($"EntityAnalysisModelListValue.Count: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Registers a new value under a List in the caller's tenant. Not idempotent -- calling " +
                     "twice creates two rows.")]
        [ServiceOperation("EntityAnalysisModelListValueCreate", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelListValueDto> InsertAsync(
            [Description("The List Value to create.")]
            EntityAnalysisModelListValueDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "Create", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelListValue.Create: entry user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("EntityAnalysisModelListValue.Create");

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"EntityAnalysisModelListValue.Create: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                ListValuePoco saved;
                try
                {
                    saved = await repository.InsertAsync(EntityAnalysisModelListValueMapper.ToPoco(model), token)
                        .ConfigureAwait(false);
                }
                catch (InvalidOperationException)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"EntityAnalysisModelListValue.Create: raced a duplicate value user={userName}");
                    }

                    throw DuplicateValueException();
                }

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info($"EntityAnalysisModelListValue.Create: created Id={saved.Id} user={userName}");
                }

                return EntityAnalysisModelListValueMapper.ToDto(saved);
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
                    log.Debug($"EntityAnalysisModelListValue.Create: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModelListValue.Create: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Validates a List Value without saving it, running every check a create (Id 0) or an " +
                     "update (any other Id) would run, and returns each failure. Nothing is stored or changed.")]
        [ServiceOperation("EntityAnalysisModelListValueValidate", OperationKind.Read, Idempotent = true)]
        public async Task<ValidationResultDto> ValidateAsync(
            [Description("The List Value to validate.")]
            EntityAnalysisModelListValueDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "Validate", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelListValue.Validate: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("EntityAnalysisModelListValue.Validate");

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
                log.Error($"EntityAnalysisModelListValue.Validate: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Updates an existing value in the caller's tenant, identified by its Id. Idempotent -- " +
                     "repeating the same update has no further effect beyond incrementing Version.")]
        [ServiceOperation("EntityAnalysisModelListValueUpdate", OperationKind.Write, Idempotent = true)]
        public async Task<EntityAnalysisModelListValueDto> UpdateAsync(
            [Description("The List Value to update. Id selects the row; identity/tenant/audit fields are " +
                         "server-owned and ignored.")]
            EntityAnalysisModelListValueDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "Update", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelListValue.Update: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                var modelId = model.Id;
                EnsurePermitted("EntityAnalysisModelListValue.Update");

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"EntityAnalysisModelListValue.Update: validation failed id={modelId} " +
                                 $"user={userName} props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                ListValuePoco saved;

                try
                {
                    saved = await repository.UpdateAsync(EntityAnalysisModelListValueMapper.ToPoco(model), token)
                        .ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelListValue.Update: id={modelId} not found, deleted, expired, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException("The List Value was not found.", ex);
                }
                catch (InvalidOperationException)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelListValue.Update: id={modelId} raced a duplicate value user={userName}");
                    }

                    throw DuplicateValueException();
                }

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"EntityAnalysisModelListValue.Update: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return EntityAnalysisModelListValueMapper.ToDto(saved);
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
                    log.Debug($"EntityAnalysisModelListValue.Update: cancelled id={model?.Id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"EntityAnalysisModelListValue.Update: unexpected failure id={model?.Id} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Deletes a value in the caller's tenant by its Id. Reversible at the data level, but treat " +
                     "as destructive -- the value immediately stops being available for reference by rules.")]
        [ServiceOperation("EntityAnalysisModelListValueDelete", OperationKind.Delete, Idempotent = true,
            Destructive = true)]
        public async Task DeleteAsync(
            [Description("Numeric identifier of the List Value to delete.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "Delete", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelListValue.Delete: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelListValue.Delete");

                try
                {
                    await repository.DeleteAsync(id, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelListValue.Delete: id={id} not found, already deleted, expired, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException("The List Value was not found.", ex);
                }

                op.Entity(id);
                op.Deleted();

                if (log.IsInfoEnabled)
                {
                    log.Info($"EntityAnalysisModelListValue.Delete: soft-deleted Id={id} user={userName}");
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
                    log.Debug($"EntityAnalysisModelListValue.Delete: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityAnalysisModelListValue.Delete: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Loads one or more CSV files of values into a List in the caller's tenant. Each line is one " +
                     "value: the first comma-separated column is the value, the optional second column an " +
                     "ISO 8601 round-trip delete expiry date (unparseable dates are ignored). All files are " +
                     "loaded in one transaction; rows that fail individually are counted as errors on the upload " +
                     "record and skipped, but a failure of the operation itself rolls everything back. An upload " +
                     "record is written per file. Not idempotent -- calling twice loads the values twice.")]
        [ServiceOperation("EntityAnalysisModelListValueUploadCsv", OperationKind.Write, Idempotent = false)]
        public async Task<List<EntityAnalysisModelListValueCsvUploadResultDto>> UploadCsvAsync(
            [Description("Numeric identifier of the parent List the values are loaded into.")]
            int entityAnalysisModelListId,
            [Description("The CSV files to load.")]
            IReadOnlyList<EntityAnalysisModelListValueCsvFileDto>? files,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "UploadCsv", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"EntityAnalysisModelListValue.UploadCsv: entry entityAnalysisModelListId={entityAnalysisModelListId} " +
                    $"files={files?.Count ?? 0} user={userName}");
            }

            var inTransaction = false;

            try
            {
                EnsurePermitted("EntityAnalysisModelListValue.UploadCsv");

                var parent = await parentRepository.GetByIdAsync(entityAnalysisModelListId, token)
                    .ConfigureAwait(false);

                if (parent == null)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"EntityAnalysisModelListValue.UploadCsv: entityAnalysisModelListId={entityAnalysisModelListId} " +
                            $"not found, deleted, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException(strings[EntityAnalysisModelListValueResources.ListNotFound]);
                }

                var results = new List<EntityAnalysisModelListValueCsvUploadResultDto>();

                if (files == null || files.Count == 0)
                {
                    return results;
                }

                foreach (var file in files)
                {
                    await EnsureScannedAsync(file, token).ConfigureAwait(false);
                }

                await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);
                inTransaction = true;

                foreach (var file in files)
                {
                    results.Add(await LoadFileAsync(entityAnalysisModelListId, file, token).ConfigureAwait(false));
                }

                await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);
                inTransaction = false;

                op.Entity(results[^1].Id);
                op.Rows(results.Sum(s => s.Records));
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"EntityAnalysisModelListValue.UploadCsv: files={results.Count} records={results.Sum(s => s.Records)} " +
                        $"errors={results.Sum(s => s.Errors)} entityAnalysisModelListId={entityAnalysisModelListId} user={userName}");
                }

                return results;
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
                await RollbackAsync(inTransaction).ConfigureAwait(false);

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"EntityAnalysisModelListValue.UploadCsv: cancelled entityAnalysisModelListId={entityAnalysisModelListId} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                await RollbackAsync(inTransaction).ConfigureAwait(false);

                log.Error(
                    $"EntityAnalysisModelListValue.UploadCsv: unexpected failure entityAnalysisModelListId={entityAnalysisModelListId} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Resubmits a rejected List Value for approval again, unchanged, opening a fresh approval " +
                     "cycle without requiring an edit. Use after a rejection was explained and the maker still " +
                     "wants the same change (including a delete) approved.")]
        [ServiceOperation("EntityAnalysisModelListValueResubmit", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelListValueDto> ResubmitAsync(
            [Description("Numeric identifier of the List Value to resubmit.")]
            int id,
            [Description("Optional note explaining why this is being resubmitted.")]
            string? note = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "Resubmit", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);
            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelListValue.Resubmit: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelListValue.Resubmit");

                ListValuePoco saved;
                try
                {
                    saved = await repository.ResubmitAsync(id, note, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    throw new NotFoundException("The List Value was not found.", ex);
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
                        $"EntityAnalysisModelListValue.Resubmit: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return EntityAnalysisModelListValueMapper.ToDto(saved);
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
                log.Error($"EntityAnalysisModelListValue.Resubmit: unexpected failure id={id} user={userName}",
                    ex);
                throw;
            }
        }

        [Description("Retracts a rejected List Value, restoring it to its last approved version (including " +
                     "undeleting it, if the rejected change was a delete) without opening a new approval cycle. " +
                     "Use when the maker agrees with the rejection and wants to abandon the change.")]
        [ServiceOperation("EntityAnalysisModelListValueRetract", OperationKind.Write, Idempotent = false)]
        public async Task<EntityAnalysisModelListValueDto> RetractAsync(
            [Description("Numeric identifier of the List Value to retract.")]
            int id,
            [Description("Optional note explaining why this is being retracted.")]
            string? note = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelListValue", "Retract", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);
            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelListValue.Retract: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted("EntityAnalysisModelListValue.Retract");

                ListValuePoco saved;
                try
                {
                    saved = await repository.RetractAsync(id, note, token: token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    throw new NotFoundException("The List Value was not found.", ex);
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
                        $"EntityAnalysisModelListValue.Retract: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                return EntityAnalysisModelListValueMapper.ToDto(saved);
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
                log.Error($"EntityAnalysisModelListValue.Retract: unexpected failure id={id} user={userName}",
                    ex);
                throw;
            }
        }

        private static ApprovalRefusedException Refused(string message)
        {
            return new ApprovalRefusedException(message, [message]);
        }

        private async Task EnsureScannedAsync(EntityAnalysisModelListValueCsvFileDto file, CancellationToken token)
        {
            var subject = new UploadScanSubject(UploadScanSource.ListCsv, tenantRegistryId, userName, file.FileName);
            var (content, refusal) = await uploadScanGuard.InspectStreamAsync(subject, file.Content, token)
                .ConfigureAwait(false);

            file.Content = content;

            if (refusal is not null)
            {
                throw new DtoValidationException(new ValidationResult(
                    [new ValidationFailure("files", refusal.Message) { ErrorCode = refusal.Code }]));
            }
        }

        private async Task<EntityAnalysisModelListValueCsvUploadResultDto> LoadFileAsync(int entityAnalysisModelListId,
            EntityAnalysisModelListValueCsvFileDto file, CancellationToken token)
        {
            using var reader = new StreamReader(file.Content);

            var records = 0;
            var errors = 0;

            while (reader.Peek() >= 0)
            {
                token.ThrowIfCancellationRequested();

                var line = await reader.ReadLineAsync(token).ConfigureAwait(false);
                var splits = line?.Split(",");

                if (string.IsNullOrWhiteSpace(splits?[0]) || splits[0].Length > MaxListValueLength)
                {
                    errors++;

                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"EntityAnalysisModelListValue.UploadCsv: rejected blank or over-long value " +
                                 $"entityAnalysisModelListId={entityAnalysisModelListId} user={userName}");
                    }

                    continue;
                }

                var newExpiryDate = splits.Length > 1 ? ParseDeleteExpiryDate(splits[1]) : null;

                if (splits.Length > 1 && !string.IsNullOrWhiteSpace(splits[1]) &&
                    (newExpiryDate == null || newExpiryDate <= DateTime.UtcNow))
                {
                    errors++;

                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"EntityAnalysisModelListValue.UploadCsv: rejected unparseable or past Delete " +
                                 $"Expiry Date entityAnalysisModelListId={entityAnalysisModelListId} user={userName}");
                    }

                    continue;
                }

                await dbContext.ExecuteAsync("SAVEPOINT csv_row", token).ConfigureAwait(false);

                try
                {
                    var existing = await repository
                        .GetByListIdAndValueAsync(entityAnalysisModelListId, splits[0], token)
                        .ConfigureAwait(false);

                    switch (existing)
                    {
                        case null when await repository.ExistsUnresolvedDeletionAsync(
                                entityAnalysisModelListId, 0, splits[0], token)
                            .ConfigureAwait(false):
                            await dbContext.ExecuteAsync("RELEASE SAVEPOINT csv_row", token).ConfigureAwait(false);
                            errors++;
                            if (log.IsWarnEnabled)
                            {
                                log.Warn($"EntityAnalysisModelListValue.UploadCsv: rejected value awaiting " +
                                         $"deletion approval entityAnalysisModelListId={entityAnalysisModelListId} " +
                                         $"user={userName}");
                            }

                            break;
                        case null:
                            await repository.InsertAsync(new ListValuePoco
                            {
                                EntityAnalysisModelListId = entityAnalysisModelListId,
                                ListValue = splits[0],
                                DeleteExpiryDate = newExpiryDate
                            }, token).ConfigureAwait(false);

                            await dbContext.ExecuteAsync("RELEASE SAVEPOINT csv_row", token).ConfigureAwait(false);
                            records += 1;
                            break;
                        case not null when SameExpiryDate(existing.DeleteExpiryDate, newExpiryDate):
                            await dbContext.ExecuteAsync("RELEASE SAVEPOINT csv_row", token).ConfigureAwait(false);
                            records += 1;
                            break;
                        default:
                            await dbContext.ExecuteAsync("RELEASE SAVEPOINT csv_row", token).ConfigureAwait(false);
                            errors++;
                            if (log.IsWarnEnabled)
                            {
                                log.Warn($"EntityAnalysisModelListValue.UploadCsv: rejected duplicate value " +
                                         $"entityAnalysisModelListId={entityAnalysisModelListId} user={userName}");
                            }

                            break;
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception e) when (e is not OutOfMemoryException)
                {
                    errors++;
                    log.Error(e.ToString());
                    await dbContext.ExecuteAsync("ROLLBACK TO SAVEPOINT csv_row", token).ConfigureAwait(false);
                }
            }

            var saved = await uploadRepository.InsertAsync(new EntityAnalysisModelListCsvFileUpload
            {
                FileName = SanitiseFileName(file.FileName),
                Records = records,
                Errors = errors,
                Length = file.Length,
                EntityAnalysisModelListId = entityAnalysisModelListId
            }, token).ConfigureAwait(false);

            return new EntityAnalysisModelListValueCsvUploadResultDto
            {
                Id = saved.InheritedId,
                FileName = saved.FileName,
                EntityAnalysisModelListId = entityAnalysisModelListId,
                Records = records,
                Errors = errors,
                Length = file.Length
            };
        }

        private async Task RollbackAsync(bool inTransaction)
        {
            if (!inTransaction)
            {
                return;
            }

            try
            {
                await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"EntityAnalysisModelListValue.UploadCsv: rollback failed user={userName}", ex);
                }
            }
        }

        private static string SanitiseFileName(string? fileName)
        {
            var leaf = (fileName ?? string.Empty).Split('/', '\\').Last();
            var cleaned = new string(leaf.Where(c => !char.IsControl(c)).ToArray());

            return cleaned.Length > 255 ? cleaned[..255] : cleaned;
        }

        private static DateTime? ParseDeleteExpiryDate(string value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   DateTime.TryParseExact(value, "O", CultureInfo.InvariantCulture,
                       DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed)
                ? parsed
                : null;
        }

        private static bool SameExpiryDate(DateTime? stored, DateTime? requested)
        {
            if (stored is null || requested is null)
            {
                return stored is null && requested is null;
            }

            return Math.Abs((stored.Value - requested.Value).TotalSeconds) < 1;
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

            throw new ForbiddenException(strings[EntityAnalysisModelListValueResources.PermissionDenied],
                permissions);
        }

        private DtoValidationException DuplicateValueException()
        {
            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(nameof(EntityAnalysisModelListValueDto.ListValue),
                    strings[EntityAnalysisModelListValueResources.ListValueDuplicate])
                {
                    ErrorCode = "ListValueDuplicate"
                }
            ]));
        }
    }
}