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

using Jube.Dto.Options;
using Jube.Data.Extraction;
using Jube.Data.Helpers.Exceptions;
using System.ComponentModel;
using Jube.Data.Query.GetArchiveBacktestSampleQuery;
using Jube.Data.Query.GetCaseWorkflowPreviewModelByCaseWorkflowIdQuery;
using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery;
using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery.Models;
using Jube.Data.Context;
using Jube.Data.Naming;
using Jube.Data.Repository;
using Jube.Dto.Filter;
using Jube.Dto.Repository.CaseWorkflowXPath;
using Jube.Dto.Validation;
using FluentValidation.Results;
using Jube.Resources;
using Jube.Service.Agent;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.CaseWorkflowXPath;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.CaseWorkflowXPath;
using log4net;
using Microsoft.Extensions.Localization;
using RuleRepository = Jube.Data.Repository.CaseWorkflowXPathRepository;

namespace Jube.Service.Repository.CaseWorkflowXPath
{
    public sealed class CaseWorkflowXPathService
    {
        private static readonly int[] permissions = [20];
        private static readonly int[] activeOnlyPermissions = [20, 1];
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly RuleRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly CaseWorkflowXPathDtoValidator validator;

        private CaseWorkflowXPathService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            repository = new RuleRepository(dbContext, userName);
            validator = new CaseWorkflowXPathDtoValidator(repository, strings);
        }

        public static IReadOnlyList<int> ActiveOnlyPermissions => activeOnlyPermissions;
        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<CaseWorkflowXPathService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseWorkflowXPathService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseWorkflowXPathResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("CaseWorkflowXPath.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseWorkflowXPathResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseWorkflowXPath.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseWorkflowXPathResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseWorkflowXPathService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists every Case Workflow XPath extraction visible to the caller's tenant, across all " +
                     "parent Case Workflows. Unbounded -- prefer ListAsync for agent/tool use.")]
        public async Task<List<CaseWorkflowXPathDto>> GetAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.List: entry user={userName}");
            }

            try
            {
                EnsurePermitted("CaseWorkflowXPath.List", permissions);
                var dtos = CaseWorkflowXPathMapper.ToDto(await repository.GetAsync(token).ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"CaseWorkflowXPath.List: {dtos.Count} rows user={userName}");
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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseWorkflowXPath.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists Case Workflow XPath extractions visible to the caller's tenant, Id-ascending, " +
                     "capped at 'take' rows. Call again with 'afterId' set to the last Id returned to page " +
                     "further.")]
        [ServiceOperation("CaseWorkflowXPathList", OperationKind.Read, Idempotent = true)]
        public async Task<PagedResult<CaseWorkflowXPathDto>> ListAsync(
            [Description("Maximum rows to return, clamped to 200.")]
            int take = 50,
            [Description("Id to page after; omit for the first page.")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.List: entry user={userName} take={take} afterId={afterId}");
            }

            try
            {
                EnsurePermitted("CaseWorkflowXPath.List", permissions);
                var clampedTake = Math.Clamp(take, 1, 200);

                var all = CaseWorkflowXPathMapper.ToDto(await repository.GetAsync(token).ConfigureAwait(false))
                    .OrderBy(d => d.Id)
                    .Where(d => afterId == null || d.Id > afterId)
                    .ToList();

                var page = all.Take(clampedTake).ToList();
                op.Rows(page.Count);

                return new PagedResult<CaseWorkflowXPathDto>(page);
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
                log.Error($"CaseWorkflowXPath.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the fields a query builder JSON filter over Case WorkflowXPaths may " +
                     "use, with each field's type, the operators allowed for it and what it " +
                     "means. Use them as rule ids in CaseWorkflowXPathFilter and " +
                     "CaseWorkflowXPathCount.")]
        [ServiceOperation("CaseWorkflowXPathFilterFields", OperationKind.Read, Idempotent = true)]
        public async Task<List<FilterFieldDto>> FilterFieldsAsync(
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "FilterFields", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.FilterFields: entry user={userName}");
            }

            try
            {
                EnsurePermitted("CaseWorkflowXPath.FilterFields", permissions);
                await Task.CompletedTask.ConfigureAwait(false);
                var result = DtoFilter.Fields<CaseWorkflowXPathDto>();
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
                log.Error($"CaseWorkflowXPath.FilterFields: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns the Case WorkflowXPaths in the caller's tenant matching query " +
                     "builder JSON (the same format as the rule builder, over the fields from " +
                     "CaseWorkflowXPathFilterFields), ordered by id and capped at 'take' rows " +
                     "(max 200). If 'more' is true, call again with 'afterId' set to the last " +
                     "returned Id to continue. Invalid JSON is not an error: Valid is false and " +
                     "Errors gives each problem with its JSON path.")]
        [ServiceOperation("CaseWorkflowXPathFilter", OperationKind.Read, Idempotent = true)]
        public async Task<FilterResultDto<CaseWorkflowXPathDto>> FilterAsync(
            [Description(
                "Query builder JSON selecting the Case WorkflowXPaths, using the fields from CaseWorkflowXPathFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description("Maximum number of rows to return; clamped to 200.")]
            int take = 50,
            [Description("When set, only rows with an Id greater than this value are returned (keyset paging).")]
            int? afterId = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "Filter", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.Filter: entry take={take} afterId={afterId} user={userName}");
            }

            try
            {
                EnsurePermitted("CaseWorkflowXPath.Filter", permissions);
                var rows = CaseWorkflowXPathMapper.ToDto(await repository.GetAsync(token).ConfigureAwait(false));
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
                log.Error($"CaseWorkflowXPath.Filter: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Counts the Case WorkflowXPaths in the caller's tenant matching query " +
                     "builder JSON (over the fields from CaseWorkflowXPathFilterFields; empty " +
                     "counts all), optionally broken down by the values of one field. Invalid " +
                     "JSON is not an error: Valid is false and Errors gives each problem with " +
                     "its JSON path.")]
        [ServiceOperation("CaseWorkflowXPathCount", OperationKind.Read, Idempotent = true)]
        public async Task<FilterCountResultDto> CountAsync(
            [Description(
                "Query builder JSON selecting the Case WorkflowXPaths, using the fields from CaseWorkflowXPathFilterFields; empty selects all.")]
            string? builderJson = null,
            [Description(
                "A field from CaseWorkflowXPathFilterFields to count the matching rows by, e.g. Active; empty for a single total.")]
            string? groupBy = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "Count", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.Count: entry groupBy={groupBy} user={userName}");
            }

            try
            {
                EnsurePermitted("CaseWorkflowXPath.Count", permissions);
                var rows = CaseWorkflowXPathMapper.ToDto(await repository.GetAsync(token).ConfigureAwait(false));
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
                log.Error($"CaseWorkflowXPath.Count: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists Case Workflow XPath extractions belonging to a parent Case Workflow, visible to " +
                     "the caller's tenant, Id-ascending, including inactive ones.")]
        public async Task<List<CaseWorkflowXPathDto>> GetByCaseWorkflowIdAsync(int caseWorkflowId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "ListByWorkflow", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.ListByWorkflow: entry caseWorkflowId={caseWorkflowId} " +
                          $"user={userName}");
            }

            try
            {
                EnsurePermitted("CaseWorkflowXPath.ListByWorkflow", permissions);

                var dtos = CaseWorkflowXPathMapper.ToDto(
                    await repository.GetByCasesWorkflowIdOrderByIdDescAsync(caseWorkflowId, token)
                        .ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"CaseWorkflowXPath.ListByWorkflow: {dtos.Count} rows " +
                              $"caseWorkflowId={caseWorkflowId} user={userName}");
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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"CaseWorkflowXPath.ListByWorkflow: unexpected failure " +
                          $"caseWorkflowId={caseWorkflowId} user={userName}", ex);

                throw;
            }
        }

        [Description("Lists active, Drill-enabled Case Workflow XPath extractions belonging to a parent Case " +
                     "Workflow that the caller holds a role grant on, visible to the caller's tenant.")]
        [ServiceOperation("CaseWorkflowXPathListByWorkflowIdActiveDrillOnly", OperationKind.Read, Idempotent = true)]
        public async Task<List<CaseWorkflowXPathDto>> GetByCasesWorkflowIdActiveOnlyAsync(
            [Description("Identifier of the parent Case Workflow.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "ListByWorkflowIdActiveDrillOnly", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.ListByWorkflowIdActiveDrillOnly: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted("CaseWorkflowXPath.ListByWorkflowIdActiveDrillOnly", activeOnlyPermissions);

                var dtos = CaseWorkflowXPathMapper.ToDto(await ArchiveKeysOnlyAsync(id,
                    await repository.GetByCasesWorkflowIdActiveDrillOnlyAsync(id, token).ConfigureAwait(false),
                    token).ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"CaseWorkflowXPath.ListByWorkflowIdActiveDrillOnly: {dtos.Count} rows id={id} " +
                              $"user={userName}");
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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"CaseWorkflowXPath.ListByWorkflowIdActiveDrillOnly: unexpected failure id={id} " +
                          $"user={userName}", ex);

                throw;
            }
        }

        [Description("Lists active, Drill-enabled Case Workflow XPath extractions belonging to a parent Case " +
                     "Workflow (identified by the workflow's Guid) that the caller holds a role grant on, " +
                     "visible to the caller's tenant.")]
        [ServiceOperation("CaseWorkflowXPathListByWorkflowGuidActiveDrillOnly", OperationKind.Read,
            Idempotent = true)]
        public async Task<List<CaseWorkflowXPathDto>> GetByCasesWorkflowGuidActiveOnlyAsync(
            [Description("Guid of the parent Case Workflow.")]
            Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "ListByWorkflowGuidActiveDrillOnly", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.ListByWorkflowGuidActiveDrillOnly: entry guid={guid} " +
                          $"user={userName}");
            }

            try
            {
                EnsurePermitted("CaseWorkflowXPath.ListByWorkflowGuidActiveDrillOnly", activeOnlyPermissions);

                var rows = (await repository.GetByCasesWorkflowGuidActiveDrillOnlyAsync(guid, token)
                    .ConfigureAwait(false)).ToList();
                var dtos = CaseWorkflowXPathMapper.ToDto(rows.Count == 0
                    ? rows
                    : await ArchiveKeysOnlyAsync(rows[0].CaseWorkflowId.GetValueOrDefault(), rows, token)
                        .ConfigureAwait(false));
                op.Rows(dtos.Count);

                if (log.IsDebugEnabled)
                {
                    log.Debug($"CaseWorkflowXPath.ListByWorkflowGuidActiveDrillOnly: {dtos.Count} rows " +
                              $"guid={guid} user={userName}");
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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"CaseWorkflowXPath.ListByWorkflowGuidActiveDrillOnly: unexpected failure guid={guid} " +
                          $"user={userName}", ex);

                throw;
            }
        }

        [Description("Returns a single Case Workflow XPath extraction by Id, or null if it doesn't exist or " +
                     "isn't visible to the caller's tenant.")]
        [ServiceOperation("CaseWorkflowXPathGet", OperationKind.Read, Idempotent = true)]
        public async Task<CaseWorkflowXPathDto?> GetByIdAsync(
            [Description("Server-assigned identifier of the Case Workflow XPath extraction.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "Get", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.Get: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted("CaseWorkflowXPath.Get", permissions);
                var entity = await repository.GetByIdAsync(id, token).ConfigureAwait(false);
                var dto = CaseWorkflowXPathMapper.ToDto(entity);

                if (entity == null && log.IsDebugEnabled)
                {
                    log.Debug($"CaseWorkflowXPath.Get: id={id} not found or not visible to tenant user={userName}");
                }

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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseWorkflowXPath.Get: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        [Description("Returns a single Case Workflow XPath extraction by Id, or null if it doesn't exist or " +
                     "isn't visible to the caller's tenant.")]
        [ServiceOperation("CaseWorkflowXPathGetByGuid", OperationKind.Read, Idempotent = true)]
        public async Task<CaseWorkflowXPathDto?> GetByGuidAsync(
            [Description("Server-assigned identifier of the Case Workflow XPath extraction.")]
            Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "GetByGuid", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.GetByGuid: entry guid={guid} user={userName}");
            }

            try
            {
                EnsurePermitted("CaseWorkflowXPath.GetByGuid", permissions);
                var entity = await repository.GetByGuidAsync(guid, token).ConfigureAwait(false);
                var dto = CaseWorkflowXPathMapper.ToDto(entity);

                if (entity == null && log.IsDebugEnabled)
                {
                    log.Debug(
                        $"CaseWorkflowXPath.GetByGuid: guid={guid} not found or not visible to tenant user={userName}");
                }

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
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseWorkflowXPath.GetByGuid: unexpected failure guid={guid} user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the fields of the workflow's model a Case Workflow XPath extraction may read: request " +
                     "XPaths, the entry key, inline functions, abstraction rules, abstraction calculations, TTL " +
                     "counters, HTTP adaptations, activation rules, dictionaries, sanctions, exhaustive adaptations, " +
                     "tags, threshold breaches, graph and IP intelligence members and model facts, each with " +
                     "its member id and whether it is flagged Archive " +
                     "Key, which an extraction needs to be drilled.")]
        [ServiceOperation("CaseWorkflowXPathFields", OperationKind.Read, Idempotent = true)]
        public async Task<List<CaseWorkflowXPathFieldDto>> FieldsAsync(
            [Description("Identifier of the parent Case Workflow.")]
            int caseWorkflowId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "Fields", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("CaseWorkflowXPath.Fields", permissions);

                var dtos = (await repository.GetSourcesByCaseWorkflowIdAsync(caseWorkflowId, token)
                        .ConfigureAwait(false))
                    .Select(f => new CaseWorkflowXPathFieldDto
                    {
                        Guid = f.Guid,
                        Name = f.Key,
                        KindId = (int)f.Kind,
                        DataTypeId = f.DataTypeId,
                        ArchiveKey = f.IsArchiveKey,
                        MemberId = (int)f.Member,
                        Id = f.Id,
                        Group = f.Group,
                        Path = f.SelectTokenPath,
                        Entity = EntityOf(f),
                        MemberName = MemberNameOf(f),
                        Label = $"{f.Id} ({KindLabel(f.Kind)})" +
                                (f.IsArchiveKey ? string.Empty : " (not an Archive Key)")
                    })
                    .OrderBy(f => f.Label, StringComparer.OrdinalIgnoreCase).ToList();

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
                log.Error(
                    $"CaseWorkflowXPath.Fields: unexpected failure caseWorkflowId={caseWorkflowId} user={userName}",
                    ex);
                throw;
            }
        }

        [Description("Previews what a Case Workflow XPath source would extract: reads the newest archived " +
                     "transactions of the workflow's model (at most 50) and returns, for each member of the chosen " +
                     "source, its path, data type, how many of the rows carry a value and up to five distinct sample " +
                     "values. With CompositionKindId and Composition it returns the parts as members and the derived " +
                     "value as Result. Encrypted fields return no values. Nothing is stored or changed.")]
        [ServiceOperation("CaseWorkflowXPathPreview", OperationKind.Read, Idempotent = true)]
        public async Task<CaseWorkflowXPathPreviewDto> PreviewAsync(
            [Description("The workflow, the source field returned by CaseWorkflowXPathFields and the row limit.")]
            CaseWorkflowXPathPreviewRequestDto? request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "Preview", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.Preview: entry caseWorkflowId={request?.CaseWorkflowId} " +
                          $"user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(request);
                EnsurePermitted("CaseWorkflowXPath.Preview", permissions);

                var results = await new CaseWorkflowXPathPreviewRequestDtoValidator(strings)
                    .ValidateAsync(request, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    throw new DtoValidationException(results);
                }

                var model = await new GetCaseWorkflowPreviewModelByCaseWorkflowIdQuery(dbContext, tenantRegistryId,
                    userName).ExecuteAsync(request.CaseWorkflowId, token).ConfigureAwait(false);

                if (model == null)
                {
                    throw new NotFoundException(strings[CaseWorkflowXPathResources.CaseWorkflowNotFound]);
                }

                var fields = await new GetCaseFieldCatalogueByEntityAnalysisModelIdQuery(dbContext)
                    .ExecuteAsync(model.EntityAnalysisModelId, token).ConfigureAwait(false);

                List<CaseField> members;
                ExtractionExpression? expression = null;

                if (request.CompositionKindId == 0)
                {
                    var chosen = fields.FirstOrDefault(f =>
                        f.Guid == request.SourceGuid && (int)f.Member == request.SourceMemberId);

                    if (chosen == null)
                    {
                        throw new DtoValidationException(new ValidationResult(
                        [
                            new ValidationFailure(nameof(request.SourceGuid),
                                strings[CaseWorkflowXPathResources.SourceNotFound]) { ErrorCode = "SourceNotFound" }
                        ]));
                    }

                    members =
                    [
                        .. fields.Where(f => f.Kind == chosen.Kind && f.Group == chosen.Group
                                                                   && EntityOf(f) == EntityOf(chosen))
                    ];
                }
                else
                {
                    var byId = ExtractionExpression.ById(fields);
                    var kind = (CompositionKind)request.CompositionKindId;
                    var error = ExtractionCompositionParser.Parse(kind, request.Composition, byId).Error;

                    if (error != null)
                    {
                        throw new DtoValidationException(new ValidationResult(
                            [CompositionFailure.Of(nameof(request.Composition), error, strings)]));
                    }

                    expression = ExtractionExpression.Compose(kind, request.Composition, byId);
                    members = [.. expression.Parts];
                }

                var rows = await new GetArchiveBacktestSampleQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(model.EntityAnalysisModelId, null, null, request.Limit, token)
                    .ConfigureAwait(false);

                var documents = rows.Select(r => CaseWorkflowXPathPreviewSampler.Parse(r.Json)).ToList();

                op.Rows(rows.Count);

                return new CaseWorkflowXPathPreviewDto
                {
                    RowCount = rows.Count,
                    Members =
                    [
                        .. members.Select(f => CaseWorkflowXPathPreviewSampler.Sample(f,
                            expression == null ? MemberNameOf(f) : f.Id, Masked(f), documents))
                    ],
                    Result = expression == null
                        ? null
                        : CaseWorkflowXPathPreviewSampler.Sample(expression, members.Any(Masked), documents)
                };

                bool Masked(CaseField f) =>
                    f.EncryptionId > 0 || model.EncryptedInlineFunctionGuids.Contains(f.Guid);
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
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseWorkflowXPath.Preview: unexpected failure " +
                          $"caseWorkflowId={request?.CaseWorkflowId} user={userName}", ex);
                throw;
            }
        }

        private static string EntityOf(CaseField field)
        {
            return field.Kind switch
            {
                CaseFieldSourceKind.EntityAnalysisModelGraphRecall or CaseFieldSourceKind.EntityAnalysisModelSvirfd =>
                    field.PathSegments[1],
                CaseFieldSourceKind.EntityAnalysisModel when field.Group == "Model" => field.Group,
                _ => field.Key
            };
        }

        private static string MemberNameOf(CaseField field)
        {
            return field.Kind switch
            {
                CaseFieldSourceKind.EntityAnalysisModelGraphRecall or CaseFieldSourceKind.EntityAnalysisModelSvirfd =>
                    field.Key,
                CaseFieldSourceKind.EntityAnalysisModel when field.Group == "Model" => field.Key,
                _ => field.Member.ToString()
            };
        }

        private static string KindLabel(CaseFieldSourceKind kind)
        {
            return typeof(CaseFieldSourceKind).GetField(kind.ToString())
                ?.GetCustomAttributes(typeof(DescriptionAttribute), false)
                .OfType<DescriptionAttribute>().FirstOrDefault()?.Description ?? kind.ToString();
        }

        private async Task<IEnumerable<Jube.Data.Poco.CaseWorkflowXPath>> ArchiveKeysOnlyAsync(int caseWorkflowId,
            IEnumerable<Jube.Data.Poco.CaseWorkflowXPath> rows, CancellationToken token)
        {
            var sources =
                (await repository.GetSourcesByCaseWorkflowIdAsync(caseWorkflowId, token).ConfigureAwait(false))
                .Where(f => f.IsArchiveKey).Select(f => (f.Guid, (int)f.Member)).ToHashSet();

            return
            [
                .. rows.Where(r => r.SourceGuid.HasValue
                    ? sources.Contains((r.SourceGuid.Value, r.SourceMemberId))
                    : r.CompositionKindId == 0 && !string.IsNullOrWhiteSpace(r.XPath))
            ];
        }

        private async Task<Jube.Data.Poco.CaseWorkflowXPath> WithSourceKindAsync(CaseWorkflowXPathDto model,
            CancellationToken token)
        {
            var poco = CaseWorkflowXPathMapper.ToPoco(model);
            var source = model.CompositionKindId != 0
                ? null
                : await repository.GetSourceByCaseWorkflowIdSourceGuidAsync(model.CaseWorkflowId, model.SourceGuid,
                        model.SourceMemberId, token)
                    .ConfigureAwait(false);
            poco.SourceKindId = source is null ? null : (byte)(int)source.Kind;

            return poco;
        }

        [Description("Creates a new Case Workflow XPath extraction under a parent Case Workflow, reading either one " +
                     "source field or, with CompositionKindId and Composition, a value derived from several.")]
        [ServiceOperation("CaseWorkflowXPathCreate", OperationKind.Write, Idempotent = false)]
        public async Task<CaseWorkflowXPathDto> InsertAsync(CaseWorkflowXPathDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "Insert", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.Insert: entry user={userName} name={model?.Name}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseWorkflowXPath.Insert", permissions);
                EscapeTokens(model);

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseWorkflowXPath.Insert: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var saved = await repository.InsertAsync(await WithSourceKindAsync(model, token).ConfigureAwait(false),
                    token).ConfigureAwait(false);
                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info($"CaseWorkflowXPath.Insert: created Id={saved.Id} name={saved.Name} " +
                             $"user={userName}");
                }

                return CaseWorkflowXPathMapper.ToDto(saved);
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
                log.Error($"CaseWorkflowXPath.Insert: unexpected failure user={userName} name={model?.Name}", ex);
                throw;
            }
        }

        [Description("Validates a Case WorkflowXPath without saving it, running every check a create (Id 0) or " +
                     "an update (any other Id) would run, and returns each failure. Nothing is stored or " +
                     "changed.")]
        [ServiceOperation("CaseWorkflowXPathValidate", OperationKind.Read, Idempotent = true)]
        public async Task<ValidationResultDto> ValidateAsync(
            [Description("The Case WorkflowXPath to validate.")]
            CaseWorkflowXPathDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "Validate", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.Validate: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseWorkflowXPath.Validate", permissions);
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
                log.Error($"CaseWorkflowXPath.Validate: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Updates an existing Case Workflow XPath extraction. The row must exist, be visible to " +
                     "the caller's tenant, and not be locked.")]
        [ServiceOperation("CaseWorkflowXPathUpdate", OperationKind.Write, Idempotent = true)]
        public async Task<CaseWorkflowXPathDto> UpdateAsync(CaseWorkflowXPathDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "Update", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.Update: entry id={model?.Id} user={userName}");
            }

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseWorkflowXPath.Update", permissions);
                EscapeTokens(model);

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseWorkflowXPath.Update: validation failed user={userName} id={model.Id} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var saved = await repository.UpdateAsync(await WithSourceKindAsync(model, token).ConfigureAwait(false),
                    token).ConfigureAwait(false);
                op.Entity(saved.Id);
                op.Version(saved.Version.GetValueOrDefault());
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info($"CaseWorkflowXPath.Update: Id={saved.Id} version={saved.Version} user={userName}");
                }

                return CaseWorkflowXPathMapper.ToDto(saved);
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

                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseWorkflowXPath.Update: id={model?.Id} not found, not visible, or locked " +
                             $"user={userName}");
                }

                throw new NotFoundException(strings[CaseWorkflowXPathResources.NotFound]);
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
                log.Error($"CaseWorkflowXPath.Update: unexpected failure id={model?.Id} user={userName}", ex);
                throw;
            }
        }

        [Description("Soft-deletes a Case Workflow XPath extraction. The row must exist, be visible to the " +
                     "caller's tenant, and not be locked. Reversible only by direct database action.")]
        [ServiceOperation("CaseWorkflowXPathDelete", OperationKind.Delete, Idempotent = true, Destructive = true)]
        public async Task DeleteAsync(
            [Description("Server-assigned identifier of the Case Workflow XPath extraction to delete.")]
            int id,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseWorkflowXPath", "Delete", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"CaseWorkflowXPath.Delete: entry id={id} user={userName}");
            }

            try
            {
                EnsurePermitted("CaseWorkflowXPath.Delete", permissions);
                await repository.DeleteAsync(id, token).ConfigureAwait(false);
                op.Entity(id);
                op.Deleted();

                if (log.IsInfoEnabled)
                {
                    log.Info($"CaseWorkflowXPath.Delete: soft-deleted Id={id} user={userName}");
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

                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseWorkflowXPath.Delete: id={id} not found, not visible, or locked " +
                             $"user={userName}");
                }

                throw new NotFoundException(strings[CaseWorkflowXPathResources.NotFound]);
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseWorkflowXPath.Delete: unexpected failure id={id} user={userName}", ex);
                throw;
            }
        }

        private static void EscapeTokens(CaseWorkflowXPathDto model)
        {
            model.Name = TokenName.Escape(model.Name);
        }

        private void EnsurePermitted(string op, int[] specs)
        {
            if (permissionValidation.Validate(specs))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", specs)}]");
            }

            throw new ForbiddenException(strings[CaseWorkflowXPathResources.PermissionDenied], specs);
        }
    }
}