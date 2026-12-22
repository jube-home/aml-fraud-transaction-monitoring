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
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Reporting;
using Jube.Data.Query.CreateOrUpdateVisualisationRegistryDatasourceWithValidationQuery;
using Jube.Data.Query.UpdateVisualisationRegistryDatasourceLayoutQuery;
using Jube.Data.Repository;
using Jube.Dto.Filter;
using Jube.Dto.Repository.VisualisationRegistryDatasource;
using Jube.Dto.Validation;
using Jube.Resources;
using Jube.Service.Agent;
using Jube.Service.Agent.Models;
using Jube.Service.Charts.Datasource;
using Jube.Service.Charts.Datasource.Models;
using Jube.Service.Concurrency;
using Jube.Service.DynamicSql;
using Jube.Service.Exceptions.Repository.VisualisationRegistryDatasource;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.VisualisationRegistryDatasource;
using log4net;
using Microsoft.Extensions.Localization;
using DatasourcePoco = Jube.Data.Poco.VisualisationRegistryDatasource;
using DataSqlValidationFailedException = Jube.Data.Repository.Exceptions.SqlValidationFailedException;
using CardQuery =
    Jube.Data.Query.ExecuteVisualisationRegistryDatasourceCardQuery.ExecuteVisualisationRegistryDatasourceCardQuery;
using ParameterValueInvalidException = Jube.Data.Repository.Exceptions.ParameterValueInvalidException;
using CheckSqlQuery =
    Jube.Data.Query.CheckVisualisationRegistryDatasourceSqlQuery.CheckVisualisationRegistryDatasourceSqlQuery;
using IntrospectQuery =
    Jube.Data.Query.IntrospectVisualisationRegistryDatasourceQuery.IntrospectVisualisationRegistryDatasourceQuery;

namespace Jube.Service.Repository.VisualisationRegistryDatasource
{
    public sealed class VisualisationRegistryDatasourceService
    {
        private const int MaxListTake = 200;
        private static readonly int[] listPermissions = [33];
        private static readonly int[] readPermissions = [33];
        private static readonly int[] readByParentPermissions = [33, 28, 1];
        private static readonly int[] writePermissions = [33];
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly DynamicEnvironment.DynamicEnvironment dynamicEnvironment;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly VisualisationRegistryDatasourceDisplayRules displayRules;
        private readonly VisualisationRegistryDatasourceRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly DatasourceChartText chartText;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly VisualisationRegistryDatasourceDtoValidator validator;
        private readonly VisualisationRegistryDatasourceLayoutDtoValidator layoutValidator;

        private VisualisationRegistryDatasourceService(DbContext dbContext, string userName,
            int tenantRegistryId, PermissionValidation permissionValidation, ILog log, ILog auditLog,
            IServiceChangeBus serviceChangeBus, IStringLocalizer strings, IStringLocalizer chartStrings,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
        {
            chartText = new DatasourceChartText(chartStrings);
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.dynamicEnvironment = dynamicEnvironment;
            displayRules = new VisualisationRegistryDatasourceDisplayRules(dbContext, tenantRegistryId, userName,
                chartText, strings, dynamicEnvironment, log, AllowedTablesOrNullForDenyMode);
            repository = new VisualisationRegistryDatasourceRepository(dbContext, userName);
            var visualisationRegistryRepository = new VisualisationRegistryRepository(dbContext, tenantRegistryId);

            validator = new VisualisationRegistryDatasourceDtoValidator(repository, visualisationRegistryRepository,
                strings);

            layoutValidator = new VisualisationRegistryDatasourceLayoutDtoValidator(
                visualisationRegistryRepository, strings);
        }

        public static IReadOnlyList<int> ListPermissions => listPermissions;
        public static IReadOnlyList<int> ReadByParentPermissions => readByParentPermissions;
        public static IReadOnlyList<int> ReadPermissions => readPermissions;
        public static IReadOnlyList<int> WritePermissions => writePermissions;

        public static Task<VisualisationRegistryDatasourceService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                dynamicEnvironment, LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<VisualisationRegistryDatasourceService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(VisualisationRegistryDatasourceResources));
            var chartStrings = stringLocalizerFactory.Create(typeof(DatasourceChartResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("VisualisationRegistryDatasource.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[VisualisationRegistryDatasourceResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"VisualisationRegistryDatasource.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[VisualisationRegistryDatasourceResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new VisualisationRegistryDatasourceService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings, chartStrings, dynamicEnvironment);
        }

        [Description("Lists every Datasource visible to the calling user's tenant. Unbounded -- intended for " +
                     "the administrative page, not for agent tooling (use the bounded list operation instead).")]
        public async Task<List<VisualisationRegistryDatasourceDto>> GetAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "List", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"VisualisationRegistryDatasource.List: entry user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "VisualisationRegistryDatasource.List");

                var dtos = VisualisationRegistryDatasourceMapper.ToDto(await repository.GetAsync(token)
                    .ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"VisualisationRegistryDatasource.List: {dtos.Count} rows user={userName}");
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
                    log.Debug($"VisualisationRegistryDatasource.List: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"VisualisationRegistryDatasource.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists Datasources belonging to the given Visualisation Registry, ordered by Id, scoped to " +
                     "the calling user's tenant. A caller who may edit Datasources sees every row; any other " +
                     "caller sees only the active rows, and only when they hold a role granted on the parent " +
                     "Visualisation Registry.")]
        [ServiceOperation("VisualisationRegistryDatasourceGetByVisualisationRegistryId", OperationKind.Read,
            Idempotent = true)]
        public async Task<List<VisualisationRegistryDatasourceDto>> GetByVisualisationRegistryIdAsync(
            [Description("Numeric identifier of the parent Visualisation Registry.")]
            int visualisationRegistryId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "ListByVisualisationRegistryId",
                userName, tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"VisualisationRegistryDatasource.ListByVisualisationRegistryId: entry visualisationRegistryId={visualisationRegistryId} user={userName}");
            }

            try
            {
                EnsurePermitted(readByParentPermissions,
                    "VisualisationRegistryDatasource.ListByVisualisationRegistryId");

                var rows = permissionValidation.Validate(writePermissions)
                    ? await repository.GetByVisualisationRegistryIdOrderByIdAsync(visualisationRegistryId, token)
                        .ConfigureAwait(false)
                    : (await repository.GetByVisualisationRegistryIdActiveOnlyAsync(visualisationRegistryId, token)
                        .ConfigureAwait(false)).OrderBy(o => o.Id);

                var dtos = VisualisationRegistryDatasourceMapper.ToDto(rows);

                WithholdCommandUnlessAuthor(dtos);
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"VisualisationRegistryDatasource.ListByVisualisationRegistryId: {dtos.Count} rows visualisationRegistryId={visualisationRegistryId} user={userName}");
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
                        $"VisualisationRegistryDatasource.ListByVisualisationRegistryId: cancelled visualisationRegistryId={visualisationRegistryId} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"VisualisationRegistryDatasource.ListByVisualisationRegistryId: unexpected failure visualisationRegistryId={visualisationRegistryId} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Lists active Datasources belonging to the given Visualisation Registry, visible only when " +
                     "the calling user holds a role granted on that Visualisation Registry, ordered by Priority. " +
                     "Used by the live dashboard renderer.")]
        [ServiceOperation("VisualisationRegistryDatasourceGetByVisualisationRegistryIdActiveOnly",
            OperationKind.Read, Idempotent = true)]
        public async Task<List<VisualisationRegistryDatasourceDto>> GetByVisualisationRegistryIdActiveOnlyAsync(
            [Description("Numeric identifier of the parent Visualisation Registry.")]
            int visualisationRegistryId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource",
                "ListByVisualisationRegistryIdActiveOnly", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"VisualisationRegistryDatasource.ListByVisualisationRegistryIdActiveOnly: entry visualisationRegistryId={visualisationRegistryId} user={userName}");
            }

            try
            {
                EnsurePermitted(readByParentPermissions,
                    "VisualisationRegistryDatasource.ListByVisualisationRegistryIdActiveOnly");

                var dtos = VisualisationRegistryDatasourceMapper.ToDto(await repository
                    .GetByVisualisationRegistryIdActiveOnlyAsync(visualisationRegistryId, token)
                    .ConfigureAwait(false));

                WithholdCommandUnlessAuthor(dtos);
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"VisualisationRegistryDatasource.ListByVisualisationRegistryIdActiveOnly: {dtos.Count} rows visualisationRegistryId={visualisationRegistryId} user={userName}");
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
                        $"VisualisationRegistryDatasource.ListByVisualisationRegistryIdActiveOnly: cancelled visualisationRegistryId={visualisationRegistryId} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"VisualisationRegistryDatasource.ListByVisualisationRegistryIdActiveOnly: unexpected failure visualisationRegistryId={visualisationRegistryId} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Returns one Datasource by its numeric identifier, scoped to the calling user's tenant. " +
                     "Returns null when the row does not exist or is not visible to the caller.")]
        [ServiceOperation("VisualisationRegistryDatasourceGet", OperationKind.Read, Idempotent = true)]
        public async Task<VisualisationRegistryDatasourceDto?> GetByIdAsync(
            [Description("Numeric identifier of the Datasource.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "Get", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"VisualisationRegistryDatasource.Get: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(readPermissions, "VisualisationRegistryDatasource.Get");
                var datasource = await repository.GetByIdAsync(id, token).ConfigureAwait(false);

                if (datasource == null)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"VisualisationRegistryDatasource.Get: id={id} not found or not visible to tenant user={userName}");
                    }

                    return null;
                }

                op.Entity(datasource.Id);

                var dto = VisualisationRegistryDatasourceMapper.ToDto(datasource);
                await displayRules.AttachMappingAsync(dto, token).ConfigureAwait(false);

                return dto;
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
                    log.Debug($"VisualisationRegistryDatasource.Get: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"VisualisationRegistryDatasource.Get: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Returns one Datasource by its Guid, scoped to the calling user's tenant. " +
                     "Returns null when the row does not exist or is not visible to the caller.")]
        [ServiceOperation("VisualisationRegistryDatasourceGetByGuid", OperationKind.Read, Idempotent = true)]
        public async Task<VisualisationRegistryDatasourceDto?> GetByGuidAsync(
            [Description("Globally-addressable Guid of the Datasource.")]
            Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "GetByGuid", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"VisualisationRegistryDatasource.GetByGuid: entry guid={guid} user={userName}");
            }

            try
            {
                EnsurePermitted(readPermissions, "VisualisationRegistryDatasource.GetByGuid");
                var datasource = await repository.GetByGuidAsync(guid, token).ConfigureAwait(false);

                if (datasource == null)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"VisualisationRegistryDatasource.GetByGuid: guid={guid} not found or not visible to tenant user={userName}");
                    }

                    return null;
                }

                op.Entity(datasource.Id);

                var dto = VisualisationRegistryDatasourceMapper.ToDto(datasource);
                await displayRules.AttachMappingAsync(dto, token).ConfigureAwait(false);

                return dto;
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
                    log.Debug($"VisualisationRegistryDatasource.GetByGuid: cancelled guid={guid} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"VisualisationRegistryDatasource.GetByGuid: unexpected failure guid={guid} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Lists Datasources for the caller's tenant, ordered by id, capped at 'take' rows (max " +
                     "200). If 'more' is true, call again with 'afterId' set to the last returned Id to " +
                     "continue.")]
        [ServiceOperation("VisualisationRegistryDatasourceList", OperationKind.Read, Idempotent = true)]
        public async Task<PagedResult<VisualisationRegistryDatasourceDto>> ListAsync(
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "ListPaged", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            var clampedTake = Math.Clamp(take, 1, MaxListTake);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"VisualisationRegistryDatasource.ListPaged: entry take={clampedTake} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "VisualisationRegistryDatasource.ListPaged");

                var ordered = (await repository.GetAsync(token).ConfigureAwait(false))
                    .OrderBy(o => o.Id)
                    .Where(w => !afterId.HasValue || w.Id > afterId.Value)
                    .ToList();

                var page = ordered.Take(clampedTake).ToList();

                op.Rows(page.Count);

                return new PagedResult<VisualisationRegistryDatasourceDto>(
                    VisualisationRegistryDatasourceMapper.ToDto(page));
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
                    log.Debug($"VisualisationRegistryDatasource.ListPaged: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"VisualisationRegistryDatasource.ListPaged: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the fields a query builder JSON filter over Visualisation Registry " +
                     "Datasources may use, with each field's type, the operators allowed for it " +
                     "and what it means. Use them as rule ids in " +
                     "VisualisationRegistryDatasourceFilter and " +
                     "VisualisationRegistryDatasourceCount.")]
        [ServiceOperation("VisualisationRegistryDatasourceFilterFields", OperationKind.Read, Idempotent = true)]
        public async Task<List<FilterFieldDto>> FilterFieldsAsync(
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "FilterFields", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"VisualisationRegistryDatasource.FilterFields: entry user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "VisualisationRegistryDatasource.FilterFields");
                await Task.CompletedTask.ConfigureAwait(false);
                var result = DtoFilter.Fields<VisualisationRegistryDatasourceDto>();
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
                log.Error($"VisualisationRegistryDatasource.FilterFields: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns the Visualisation Registry Datasources in the caller's tenant " +
                     "matching query builder JSON (the same format as the rule builder, over " +
                     "the fields from VisualisationRegistryDatasourceFilterFields), ordered by " +
                     "id and capped at 'take' rows (max 200). If 'more' is true, call again " +
                     "with 'afterId' set to the last returned Id to continue. Invalid JSON is " +
                     "not an error: Valid is false and Errors gives each problem with its JSON " +
                     "path.")]
        [ServiceOperation("VisualisationRegistryDatasourceFilter", OperationKind.Read, Idempotent = true)]
        public async Task<FilterResultDto<VisualisationRegistryDatasourceDto>> FilterAsync(
            [Description(
                "Query builder JSON selecting the Visualisation Registry Datasources, using the fields from VisualisationRegistryDatasourceFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "Filter", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"VisualisationRegistryDatasource.Filter: entry take={take} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "VisualisationRegistryDatasource.Filter");

                var rows = VisualisationRegistryDatasourceMapper.ToDto(await repository.GetAsync(token)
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
                log.Error($"VisualisationRegistryDatasource.Filter: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Counts the Visualisation Registry Datasources in the caller's tenant " +
                     "matching query builder JSON (over the fields from " +
                     "VisualisationRegistryDatasourceFilterFields; empty counts all), " +
                     "optionally broken down by the values of one field. Invalid JSON is not an " +
                     "error: Valid is false and Errors gives each problem with its JSON path.")]
        [ServiceOperation("VisualisationRegistryDatasourceCount", OperationKind.Read, Idempotent = true)]
        public async Task<FilterCountResultDto> CountAsync(
            [Description(
                "Query builder JSON selecting the Visualisation Registry Datasources, using the fields from VisualisationRegistryDatasourceFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description(
                "A field from VisualisationRegistryDatasourceFilterFields to count the matching rows by, e.g. Active; empty for a single total.")]
            string? groupBy = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "Count", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"VisualisationRegistryDatasource.Count: entry groupBy={groupBy} user={userName}");
            }

            try
            {
                EnsurePermitted(listPermissions, "VisualisationRegistryDatasource.Count");

                var rows = VisualisationRegistryDatasourceMapper.ToDto(await repository.GetAsync(token)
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
                log.Error($"VisualisationRegistryDatasource.Count: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Registers a new Datasource under a Visualisation Registry in the caller's tenant. The " +
                     "SQL Command is validated against the reporting connection before the row is persisted. " +
                     "Not idempotent -- calling twice creates two rows.")]
        [ServiceOperation("VisualisationRegistryDatasourceCreate", OperationKind.Write, Idempotent = false)]
        public async Task<VisualisationRegistryDatasourceDto> InsertAsync(
            [Description("The Datasource to create.")]
            VisualisationRegistryDatasourceDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "Create", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"VisualisationRegistryDatasource.Create: entry user={userName} name={model?.Name}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(writePermissions, "VisualisationRegistryDatasource.Create");

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"VisualisationRegistryDatasource.Create: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                DatasourcePoco saved;

                try
                {
                    var (roleColumns, gridHidden) =
                        await displayRules.ResolveSeriesAsync(model, token).ConfigureAwait(false);

                    saved = await UniqueViolation.GuardAsync(() =>
                                new CreateOrUpdateVisualisationRegistryDatasourceWithValidationQuery(dbContext,
                                        tenantRegistryId, userName)
                                    .ExecuteAsync(VisualisationRegistryDatasourceMapper.ToPoco(model), false, log,
                                        dynamicEnvironment.AppSettings("ReportConnectionString") ??
                                        dbContext.ConnectionString ??
                                        dynamicEnvironment.AppSettings("ConnectionString"),
                                        AllowedTablesOrNullForDenyMode(), roleColumns, gridHidden,
                                        token),
                            r => new DtoValidationException(r),
                            strings[VisualisationRegistryDatasourceResources.NameAlreadyExists])
                        .ConfigureAwait(false);
                }
                catch (DataSqlValidationFailedException ex)
                {
                    if (log.IsInfoEnabled)
                    {
                        log.Info($"VisualisationRegistryDatasource.Create: SQL validation failed user={userName}",
                            ex);
                    }

                    throw new SqlValidationFailedException(chartText.Describe(ex), ex);
                }

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"VisualisationRegistryDatasource.Create: created Id={saved.Id} name={saved.Name} " +
                        $"user={userName}");
                }

                var dto = VisualisationRegistryDatasourceMapper.ToDto(saved);
                await displayRules.AttachMappingAsync(dto, token).ConfigureAwait(false);

                return dto;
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
            catch (SqlValidationFailedException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");

                if (log.IsDebugEnabled)
                {
                    log.Debug($"VisualisationRegistryDatasource.Create: cancelled user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"VisualisationRegistryDatasource.Create: unexpected failure user={userName} " +
                          $"name={model?.Name}", ex);

                throw;
            }
        }

        [Description("Validates a Visualisation Registry Datasource without saving it, running every check a " +
                     "create (Id 0) or an update (any other Id) would run, and returns each failure. Nothing " +
                     "is stored or changed.")]
        [ServiceOperation("VisualisationRegistryDatasourceValidate", OperationKind.Read, Idempotent = true)]
        public async Task<ValidationResultDto> ValidateAsync(
            [Description("The Visualisation Registry Datasource to validate.")]
            VisualisationRegistryDatasourceDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "Validate", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"VisualisationRegistryDatasource.Validate: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(writePermissions, "VisualisationRegistryDatasource.Validate");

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
                log.Error($"VisualisationRegistryDatasource.Validate: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Reads the columns a Datasource's SQL Command would return, in SELECT order, with a " +
                     "classification of each column's type, without saving anything. The SQL goes through the " +
                     "same checks as a save: a single SELECT statement only, the table allow-list, and the " +
                     "reporting database's own planning, and it is never run beyond reading its column " +
                     "definitions. A rejected command is reported in the result with the reason, not thrown, so " +
                     "this suits checking SQL while it is being written. Nothing is stored or changed.")]
        [ServiceOperation("VisualisationRegistryDatasourceIntrospect", OperationKind.Read, Idempotent = true)]
        public async Task<VisualisationRegistryDatasourceIntrospectionDto> IntrospectAsync(
            [Description("The Visualisation Registry the Datasource belongs to and the SQL Command to inspect.")]
            VisualisationRegistryDatasourceIntrospectionRequestDto? request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "Introspect", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"VisualisationRegistryDatasource.Introspect: entry registry={request?.VisualisationRegistryId} " +
                    $"user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(request);
                EnsurePermitted(writePermissions, "VisualisationRegistryDatasource.Introspect");
                displayRules.ValidateIntrospectionRequest(request);

                try
                {
                    var columns = await new IntrospectQuery(dbContext, tenantRegistryId)
                        .ExecuteAsync(request.VisualisationRegistryId, request.Command!,
                            dynamicEnvironment.AppSettings("ReportConnectionString") ??
                            dbContext.ConnectionString ?? dynamicEnvironment.AppSettings("ConnectionString"),
                            log, AllowedTablesOrNullForDenyMode(), token, ReportLimits.From(
                                dynamicEnvironment.AppSettings("ReportStatementTimeoutSeconds"),
                                dynamicEnvironment.AppSettings("ReportMaximumCellBytes"),
                                dynamicEnvironment.AppSettings("ReportMaximumResultBytes")))
                        .ConfigureAwait(false);

                    op.Rows(columns.Count);

                    var result = new VisualisationRegistryDatasourceIntrospectionDto
                    {
                        Valid = true,
                        Columns =
                        [
                            .. columns.Select(c => new VisualisationRegistryDatasourceIntrospectionColumnDto
                            {
                                Name = c.Name,
                                Ordinal = c.Ordinal,
                                DataTypeName = c.DataTypeName,
                                DataTypeId = (int)c.DataType
                            })
                        ]
                    };

                    displayRules.DescribeChartShape(result, columns, request);

                    return result;
                }
                catch (DataSqlValidationFailedException ex)
                {
                    if (log.IsInfoEnabled)
                    {
                        log.Info($"VisualisationRegistryDatasource.Introspect: SQL rejected user={userName}", ex);
                    }

                    op.Outcome("invalid");

                    var location = ex.Position is { } at && request.Command != null
                        ? PostgresErrorPosition.LineAndColumn(request.Command, at)
                        : (Line: 0, Column: 0);

                    return new VisualisationRegistryDatasourceIntrospectionDto
                    {
                        Valid = false,
                        Error = chartText.Describe(ex),
                        ErrorLine = location.Line > 0 ? location.Line : null,
                        ErrorColumn = location.Line > 0 ? location.Column : null
                    };
                }
                catch (KeyNotFoundException ex)
                {
                    throw new NotFoundException(
                        strings[VisualisationRegistryDatasourceResources.VisualisationRegistryIdNotFound], ex);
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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"VisualisationRegistryDatasource.Introspect: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Checks the SQL Command of a Datasource without running it and without saving anything. " +
                     "Every table, column, function and clause is checked against the tables and columns the " +
                     "caller may use, with the same table allow-list and select-only rule a save applies, and " +
                     "the reporting database is consulted only for what that check cannot decide. Returns " +
                     "Valid and every finding with a code, a message in the caller's language, the line and " +
                     "column and, where one exists, the nearest permitted name; never database error text. " +
                     "Fix exactly what each finding names and check again. A rejected command is reported in " +
                     "the result, not thrown. Only VisualisationRegistryId and Command are read; use " +
                     "Introspect to see the columns the command would return.")]
        [ServiceOperation("VisualisationRegistryDatasourceCheckSql", OperationKind.Read, Idempotent = true)]
        public async Task<VisualisationRegistryDatasourceSqlCheckDto> CheckSqlAsync(
            [Description("The Visualisation Registry the Datasource belongs to and the SQL Command to check.")]
            VisualisationRegistryDatasourceIntrospectionRequestDto? request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "CheckSql", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(request);
                EnsurePermitted(writePermissions, "VisualisationRegistryDatasource.CheckSql");
                displayRules.ValidateIntrospectionRequest(request);

                var allowed = AllowedTablesOrNullForDenyMode();

                try
                {
                    var findings = await new CheckSqlQuery(dbContext, tenantRegistryId)
                        .ExecuteAsync(request.VisualisationRegistryId, request.Command!,
                            dynamicEnvironment.AppSettings("ReportConnectionString") ??
                            dbContext.ConnectionString ?? dynamicEnvironment.AppSettings("ConnectionString"), allowed,
                            token)
                        .ConfigureAwait(false);

                    var result = new VisualisationRegistryDatasourceSqlCheckDto
                    {
                        Findings =
                        [
                            .. findings.Select(f => new VisualisationRegistryDatasourceSqlFindingDto
                            {
                                Code = f.Code,
                                Message = SqlFindingText.Render(f),
                                Line = f.Line,
                                Column = f.Column,
                                Suggestion = f.Suggestion
                            })
                        ]
                    };

                    if (result.Findings.Count == 0)
                    {
                        try
                        {
                            PostgresSqlValidator.RewriteTableReferencesPreservingNamedParameters(request.Command!,
                                allowed ?? new Dictionary<string, string>());

                            if (allowed == null)
                            {
                                PostgresSqlValidator.AssertSelectOnly(request.Command!, true);
                            }
                        }
                        catch (Exception e) when (e is InvalidOperationException or ArgumentException)
                        {
                            result.Findings.Add(new VisualisationRegistryDatasourceSqlFindingDto
                            {
                                Code = DatasourceMessages.SqlSelectOnly,
                                Message = chartText.Describe(
                                    DataSqlValidationFailedException.Coded(DatasourceMessages.SqlSelectOnly))
                            });
                        }
                    }

                    result.Valid = result.Findings.Count == 0;
                    op.Rows(result.Findings.Count);

                    return result;
                }
                catch (KeyNotFoundException ex)
                {
                    throw new NotFoundException(
                        strings[VisualisationRegistryDatasourceResources.VisualisationRegistryIdNotFound], ex);
                }
                catch (DataSqlValidationFailedException ex)
                {
                    return new VisualisationRegistryDatasourceSqlCheckDto
                    {
                        Findings =
                        [
                            new VisualisationRegistryDatasourceSqlFindingDto
                                { Code = ex.Code ?? string.Empty, Message = chartText.Describe(ex) }
                        ]
                    };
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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"VisualisationRegistryDatasource.CheckSql: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the chart kinds a Datasource can be drawn as and, for each, the roles its columns fill " +
                     "(category, value, series, x, y and so on): which roles are optional, which take several " +
                     "columns and which column types they accept. Columns are assigned to roles by position unless " +
                     "a mapping says otherwise. Nothing is stored or changed.")]
        [ServiceOperation("VisualisationRegistryDatasourceChartKinds", OperationKind.Read, Idempotent = true)]
        public Task<List<VisualisationRegistryDatasourceChartKindDto>> ChartKindsAsync(
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "ChartKinds", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted(listPermissions, "VisualisationRegistryDatasource.ChartKinds");

                var kinds = DatasourceChartKinds.All.Select(k => new VisualisationRegistryDatasourceChartKindDto
                {
                    KindId = (int)k.Kind,
                    Name = chartText.KindName(k),
                    Description = chartText.KindDescription(k),
                    Roles =
                    [
                        .. k.Roles.Select(r => new VisualisationRegistryDatasourceChartRoleDto
                        {
                            RoleId = (int)r.Role,
                            Name = chartText.RoleName(r.Role),
                            Description = chartText.RoleDescription(r.Role),
                            Many = r.Many,
                            Optional = r.Optional,
                            AcceptsId = (int)r.Accepts
                        })
                    ]
                }).ToList();

                op.Rows(kinds.Count);

                return Task.FromResult(kinds);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"VisualisationRegistryDatasource.ChartKinds: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Runs a Datasource's SQL Command without saving it and returns the card exactly as the " +
                     "Visualisation page will receive it: the chart already drawn as an SVG, the rows only when " +
                     "the grid is switched on, the stylesheet the SVG needs, and the state (ready, empty or " +
                     "error) with a plain reason. The SQL is limited and checked as on save, at most 5000 rows " +
                     "are read, and nothing is stored, logged or changed. A query that fails is reported in the " +
                     "card, not thrown.")]
        [ServiceOperation("VisualisationRegistryDatasourcePreview", OperationKind.Read, Idempotent = true)]
        public async Task<VisualisationRegistryDatasourceCardDto> PreviewAsync(
            [Description("The registry, SQL Command, chart, column mapping, grid switch and card settings.")]
            VisualisationRegistryDatasourcePreviewRequestDto? request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "Preview", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug(
                    $"VisualisationRegistryDatasource.Preview: entry registry={request?.VisualisationRegistryId} " +
                    $"user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(request);
                EnsurePermitted(writePermissions, "VisualisationRegistryDatasource.Preview");

                var (kind, mapping) = displayRules.ValidatePreviewRequest(request);
                var card = request.Card;

                var identity = new DatasourceCardIdentity(0, Guid.Empty, string.Empty, request.ColumnSpan,
                    request.RowSpan, request.Priority);

                try
                {
                    var supplied = card.Parameters.Where(p => p.Value != null)
                        .ToDictionary(p => p.Id, p => p.Value!);

                    var executed = await new CardQuery(dbContext, tenantRegistryId)
                        .ExecuteAsync(request.VisualisationRegistryId, request.Command!, supplied,
                            dynamicEnvironment.AppSettings("AssumeLocalDateInPayloadExtraction")
                                .Equals("True", StringComparison.OrdinalIgnoreCase),
                            dynamicEnvironment.AppSettings("ReportConnectionString") ??
                            dbContext.ConnectionString ?? dynamicEnvironment.AppSettings("ConnectionString"),
                            log, AllowedTablesOrNullForDenyMode(), DatasourceCardAssembler.MaximumRows,
                            card.ContextId, ReportLimits.From(
                                dynamicEnvironment.AppSettings("ReportStatementTimeoutSeconds"),
                                dynamicEnvironment.AppSettings("ReportMaximumCellBytes"),
                                dynamicEnvironment.AppSettings("ReportMaximumResultBytes")), token)
                        .ConfigureAwait(false);

                    var built = DatasourceCardAssembler.Build(identity, executed.Result, executed.Milliseconds, null,
                        kind, mapping, request.IncludeGrid, card, chartText, request.TemplateText,
                        DatasourceInput.Maybe(request.GridHidden));

                    op.Rows(built.RowCount);

                    return built;
                }
                catch (DataSqlValidationFailedException ex)
                {
                    if (log.IsInfoEnabled)
                    {
                        log.Info($"VisualisationRegistryDatasource.Preview: query failed user={userName}", ex);
                    }

                    op.Outcome("invalid");

                    return DatasourceCardAssembler.Build(identity, null, 0, chartText.Describe(ex), kind, mapping,
                        request.IncludeGrid, card, chartText, request.TemplateText);
                }
                catch (ParameterValueInvalidException ex)
                {
                    throw new DtoValidationException(new ValidationResult([
                        new ValidationFailure("Card.Parameters", chartText.Describe(ex))
                            { ErrorCode = "ParameterValueInvalid" }
                    ]));
                }
                catch (KeyNotFoundException ex)
                {
                    throw new NotFoundException(
                        strings[VisualisationRegistryDatasourceResources.VisualisationRegistryIdNotFound], ex);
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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"VisualisationRegistryDatasource.Preview: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Updates an existing Datasource in the caller's tenant, identified by its Id. The SQL " +
                     "Command is re-validated against the reporting connection before the row is persisted. " +
                     "Idempotent -- repeating the same update has no further effect beyond incrementing Version.")]
        [ServiceOperation("VisualisationRegistryDatasourceUpdate", OperationKind.Write, Idempotent = true)]
        public async Task<VisualisationRegistryDatasourceDto> UpdateAsync(
            [Description("The Datasource to update. Id selects the row; identity/tenant/audit fields are " +
                         "server-owned and ignored.")]
            VisualisationRegistryDatasourceDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "Update", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"VisualisationRegistryDatasource.Update: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(writePermissions, "VisualisationRegistryDatasource.Update");

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"VisualisationRegistryDatasource.Update: validation failed id={model.Id} " +
                                 $"user={userName} props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                DatasourcePoco saved;
                var poco = VisualisationRegistryDatasourceMapper.ToPoco(model);

                try
                {
                    var (roleColumns, gridHidden) =
                        await displayRules.ResolveSeriesAsync(model, token).ConfigureAwait(false);

                    saved = await UniqueViolation.GuardAsync(() =>
                                new CreateOrUpdateVisualisationRegistryDatasourceWithValidationQuery(dbContext,
                                        tenantRegistryId, userName)
                                    .ExecuteAsync(poco, true, log,
                                        dynamicEnvironment.AppSettings("ReportConnectionString") ??
                                        dbContext.ConnectionString ??
                                        dynamicEnvironment.AppSettings("ConnectionString"),
                                        AllowedTablesOrNullForDenyMode(), roleColumns, gridHidden,
                                        token),
                            r => new DtoValidationException(r),
                            strings[VisualisationRegistryDatasourceResources.NameAlreadyExists])
                        .ConfigureAwait(false);
                }
                catch (DataSqlValidationFailedException ex)
                {
                    if (log.IsInfoEnabled)
                    {
                        log.Info($"VisualisationRegistryDatasource.Update: SQL validation failed id={model.Id} " +
                                 $"user={userName}", ex);
                    }

                    throw new SqlValidationFailedException(chartText.Describe(ex), ex);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"VisualisationRegistryDatasource.Update: id={model.Id} not found, locked, deleted, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException("The Datasource was not found.", ex);
                }

                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"VisualisationRegistryDatasource.Update: Id={saved.Id} version->{saved.Version} user={userName}");
                }

                var dto = VisualisationRegistryDatasourceMapper.ToDto(saved);
                await displayRules.AttachMappingAsync(dto, token).ConfigureAwait(false);

                return dto;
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
            catch (SqlValidationFailedException)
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
                    log.Debug($"VisualisationRegistryDatasource.Update: cancelled id={model?.Id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"VisualisationRegistryDatasource.Update: unexpected failure id={model?.Id} user={userName}",
                    ex);

                throw;
            }
        }

        [Description("Arranges the tiles of a dashboard in one step: sets the grid position, size and order of " +
                     "every Datasource listed, leaving each one's query, chart and name alone. Each tile must be " +
                     "supplied at the Version last read, and the tiles are saved together or not at all. " +
                     "Idempotent -- repeating the same layout has no further effect beyond incrementing Version.")]
        [ServiceOperation("VisualisationRegistryDatasourceUpdateLayout", OperationKind.Write, Idempotent = true)]
        public async Task<VisualisationRegistryDatasourceLayoutDto> UpdateLayoutAsync(
            [Description("The dashboard and the tiles to place on it.")]
            VisualisationRegistryDatasourceLayoutDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "UpdateLayout", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"VisualisationRegistryDatasource.UpdateLayout: entry " +
                          $"registry={model?.VisualisationRegistryId} tiles={model?.Tiles.Count} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted(writePermissions, "VisualisationRegistryDatasource.UpdateLayout");

                var results = await layoutValidator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"VisualisationRegistryDatasource.UpdateLayout: validation failed " +
                                 $"registry={model.VisualisationRegistryId} user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                List<UpdateVisualisationRegistryDatasourceLayoutQueryDto> saved;

                try
                {
                    saved = await new UpdateVisualisationRegistryDatasourceLayoutQuery(dbContext, tenantRegistryId,
                            userName)
                        .ExecuteAsync(model.VisualisationRegistryId,
                        [
                            .. model.Tiles.Select(t => new UpdateVisualisationRegistryDatasourceLayoutQueryDto
                            {
                                Id = t.Id,
                                Version = t.Version,
                                ColumnStart = t.ColumnStart == 0 ? null : t.ColumnStart,
                                RowStart = t.RowStart == 0 ? null : t.RowStart,
                                ColumnSpan = t.ColumnSpan,
                                RowSpan = t.RowSpan,
                                Priority = t.Priority
                            })
                        ], token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"VisualisationRegistryDatasource.UpdateLayout: a tile was not found, locked, " +
                                 $"deleted, or not on registry={model.VisualisationRegistryId} user={userName}");
                    }

                    throw new NotFoundException("A Datasource in the layout was not found.", ex);
                }

                op.Entity(model.VisualisationRegistryId);
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"VisualisationRegistryDatasource.UpdateLayout: registry={model.VisualisationRegistryId} " +
                        $"tiles={saved.Count} user={userName}");
                }

                return new VisualisationRegistryDatasourceLayoutDto
                {
                    VisualisationRegistryId = model.VisualisationRegistryId,
                    Tiles =
                    [
                        .. saved.Select(t => new VisualisationRegistryDatasourceLayoutTileDto
                        {
                            Id = t.Id,
                            Version = t.Version,
                            ColumnStart = t.ColumnStart.GetValueOrDefault(),
                            RowStart = t.RowStart.GetValueOrDefault(),
                            ColumnSpan = t.ColumnSpan,
                            RowSpan = t.RowSpan,
                            Priority = t.Priority
                        })
                    ]
                };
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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"VisualisationRegistryDatasource.UpdateLayout: unexpected failure " +
                    $"registry={model?.VisualisationRegistryId} user={userName}", ex);

                throw;
            }
        }

        [Description("Deletes a Datasource in the caller's tenant by its Id. Reversible at the data level, but " +
                     "treat as destructive -- the Datasource immediately stops rendering on the dashboard.")]
        [ServiceOperation("VisualisationRegistryDatasourceDelete", OperationKind.Delete, Idempotent = true,
            Destructive = true)]
        public async Task DeleteAsync(
            [Description("Numeric identifier of the Datasource to delete.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("VisualisationRegistryDatasource", "Delete", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"VisualisationRegistryDatasource.Delete: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted(writePermissions, "VisualisationRegistryDatasource.Delete");

                try
                {
                    await repository.DeleteAsync(id, token).ConfigureAwait(false);
                }
                catch (KeyNotFoundException ex)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"VisualisationRegistryDatasource.Delete: id={id} not found, locked, already deleted, or not visible to tenant user={userName}");
                    }

                    throw new NotFoundException("The Datasource was not found.", ex);
                }

                op.Entity(id);
                op.Deleted();

                if (log.IsInfoEnabled)
                {
                    log.Info($"VisualisationRegistryDatasource.Delete: soft-deleted Id={id} user={userName}");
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
                    log.Debug($"VisualisationRegistryDatasource.Delete: cancelled id={id} user={userName}");
                }

                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"VisualisationRegistryDatasource.Delete: unexpected failure id={id} user={userName}",
                    ex);

                throw;
            }
        }

        private IReadOnlyDictionary<string, string>? AllowedTablesOrNullForDenyMode()
        {
            return !dynamicEnvironment.AppSettings("EnableVisualisationDatasourceTableAllowList")
                .Equals("True", StringComparison.OrdinalIgnoreCase)
                ? null
                : DynamicSqlTableAccess.BuildVisualisationAllowedTables(userName, permissionValidation.Validate);
        }

        private void WithholdCommandUnlessAuthor(List<VisualisationRegistryDatasourceDto> dtos)
        {
            if (permissionValidation.Validate(writePermissions))
            {
                return;
            }

            foreach (var dto in dtos)
            {
                dto.Command = null;
            }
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

            throw new ForbiddenException(strings[VisualisationRegistryDatasourceResources.PermissionDenied], specs);
        }
    }
}