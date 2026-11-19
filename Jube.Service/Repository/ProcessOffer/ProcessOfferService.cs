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

using Jube.Data.Context;
using Jube.Data.Query.GetProcessCaseScopeQuery;
using Jube.Data.Repository;
using Jube.Dto.Repository.ProcessOffer;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;

namespace Jube.Service.Repository.ProcessOffer
{
    public sealed record CaseOfferContext(
        int CaseId, Guid? WorkflowGuid, Guid? StatusGuid, bool Closed, bool Locked, string? LockedUser);

    public sealed class ProcessOfferService
    {
        public const int AdministerPermission = 85;
        public const int StartPermission = 82;
        public const int MaximumOffers = 20;
        public const string AnyWhenNoneSetting = "ProcessOfferAnyWhenNoneConfigured";

        private static readonly int[] administerPermissions = [AdministerPermission];
        private static readonly int[] startPermissions = [StartPermission];

        private readonly bool anyWhenNoneConfigured;
        private readonly DbContext dbContext;
        private readonly PermissionValidation permissionValidation;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessOfferService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, bool anyWhenNoneConfigured)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.anyWhenNoneConfigured = anyWhenNoneConfigured;
        }

        public static IReadOnlyList<int> RequiredPermissions => administerPermissions;

        public static bool ReadAnyWhenNone(DynamicEnvironment.DynamicEnvironment? environment)
        {
            return string.Equals(environment?.AppSettings(AnyWhenNoneSetting), "True",
                StringComparison.OrdinalIgnoreCase);
        }

        public static async Task<ProcessOfferService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, CancellationToken token = default,
            DynamicEnvironment.DynamicEnvironment? dynamicEnvironment = null)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false) ?? throw new NotAuthenticatedException("The request is not authenticated.");

            return new ProcessOfferService(dbContext, userName, tenant,
                await PermissionValidation.CreateAsync(dbContext, userName, log, token).ConfigureAwait(false),
                ReadAnyWhenNone(dynamicEnvironment));
        }

        public async Task<List<ProcessOfferDto>> ListAsync(
            int entityKind, Guid entityGuid, CancellationToken token = default)
        {
            Require(administerPermissions, "The permission needed to see which processes are offered is not held.");
            var kind = RequireKind(entityKind);

            var rows = await new ProcessOfferRepository(dbContext, tenantRegistryId, userName)
                .ListForEntityAsync(kind, entityGuid, token).ConfigureAwait(false);

            return await ToDtosAsync(rows, token).ConfigureAwait(false);
        }

        public async Task<List<ProcessOfferDto>> ReplaceAsync(
            int entityKind, Guid entityGuid, IReadOnlyList<string>? definitionKeys, CancellationToken token = default)
        {
            Require(administerPermissions, "The permission needed to change which processes are offered is not held.");
            var kind = RequireKind(entityKind);
            var keys = (definitionKeys ?? []).Select(k => k?.Trim() ?? string.Empty).ToList();

            if (keys.Count > MaximumOffers)
            {
                throw new ValidationException($"At most {MaximumOffers} processes can be offered.");
            }

            if (keys.Any(k => k.Length is 0 or > 64))
            {
                throw new ValidationException("Each process key must be 1 to 64 characters.");
            }

            if (keys.Distinct(StringComparer.Ordinal).Count() != keys.Count)
            {
                throw new ValidationException("A process can be offered only once.");
            }

            if (!await EntityExistsAsync(kind, entityGuid, token).ConfigureAwait(false))
            {
                throw new NotFoundException(kind == ProcessOfferRepository.StatusKind
                    ? "There is no such case workflow status."
                    : "There is no such case workflow.");
            }

            var approved = (await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                .ListApprovedBpmnAsync(token).ConfigureAwait(false)).Select(a => a.DefinitionKey).ToHashSet();

            var unknown = keys.Where(k => !approved.Contains(k)).ToList();

            if (unknown.Count > 0)
            {
                throw new ValidationException(
                    $"These are not approved BPMN processes of this tenant: {string.Join(", ", unknown)}.");
            }

            var rows = await new ProcessOfferRepository(dbContext, tenantRegistryId, userName)
                .ReplaceAsync(kind, entityGuid, keys, token).ConfigureAwait(false);

            return await ToDtosAsync(rows, token).ConfigureAwait(false);
        }

        public async Task<List<ProcessOfferCaseDto>> ForCaseAsync(int caseId, CancellationToken token = default)
        {
            Require(startPermissions, "The permission needed to see which processes can be started is not held.");

            var context = await FindCaseAsync(caseId, token).ConfigureAwait(false)
                          ?? throw new NotFoundException("There is no such case.");

            return await OfferedAsync(context, token).ConfigureAwait(false);
        }

        public async Task<CaseOfferContext?> FindCaseAsync(int caseId, CancellationToken token = default)
        {
            var row = await (from c in dbContext.Case
                             join w in dbContext.CaseWorkflow on c.CaseWorkflowGuid equals w.Guid
                             from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                 .DefaultIfEmpty()
                             where c.Id == caseId && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                   && (w.Deleted == 0 || w.Deleted == null)
                             select new
                             {
                                 c.CaseWorkflowGuid,
                                 c.CaseWorkflowStatusGuid,
                                 c.ClosedStatusId,
                                 c.Locked,
                                 c.LockedUser
                             }).FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (row is not null
                && !(await new GetProcessCaseScopeQuery(dbContext, tenantRegistryId, userName)
                    .VisibleIdsAsync([caseId], token).ConfigureAwait(false)).Contains(caseId))
            {
                throw new NotFoundException("There is no such case.");
            }

            return row is null
                ? null
                : new CaseOfferContext(caseId, row.CaseWorkflowGuid, row.CaseWorkflowStatusGuid,
                    row.ClosedStatusId == 3, row.Locked == 1, row.LockedUser);
        }

        public async Task<List<ProcessOfferCaseDto>> OfferedAsync(CaseOfferContext context,
            CancellationToken token = default)
        {
            var definitions = new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName);
            var approved = await definitions.ListApprovedBpmnAsync(token).ConfigureAwait(false);
            var names = approved.ToDictionary(a => a.DefinitionKey, a => a.Name, StringComparer.Ordinal);

            var offers = await new ProcessOfferRepository(dbContext, tenantRegistryId, userName)
                .ListForCaseAsync(context.StatusGuid, context.WorkflowGuid, token).ConfigureAwait(false);

            List<(string Key, string Name)> chosen = offers.Count > 0
                ? [.. offers.Where(o => names.ContainsKey(o.DefinitionKey)).Select(o => (o.DefinitionKey, names[o.DefinitionKey]))]
                : anyWhenNoneConfigured
                    ? [.. approved.Select(a => (a.DefinitionKey, a.Name))]
                    : [];

            var result = new List<ProcessOfferCaseDto>();

            foreach (var (key, name) in chosen)
            {
                var dto = new ProcessOfferCaseDto { DefinitionKey = key, DefinitionName = name };

                await FillStartFormAsync(dto, context.WorkflowGuid, definitions, token).ConfigureAwait(false);

                result.Add(dto);
            }

            return result;
        }

        private async Task FillStartFormAsync(
            ProcessOfferCaseDto dto, Guid? workflowGuid, ProcessDefinitionRepository definitions,
            CancellationToken token)
        {
            var definition = await definitions.GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, dto.DefinitionKey,
                token).ConfigureAwait(false);

            var version = definition is null
                ? null
                : await new ProcessDefinitionVersionRepository(dbContext, userName)
                    .GetLatestApprovedAsync(definition.Id, token).ConfigureAwait(false);

            var declaration = version is null ? null : ProcessStartForm.Of($"version:{version.Id}", version.Content);

            if (declaration is null)
            {
                return;
            }

            dto.StartFormGuid = declaration.FormGuid;
            dto.StartFormVariables = declaration.Mappings.Count == 0
                ? null
                : string.Join('|', declaration.Mappings.Select(m => $"{m.Variable}={m.Field}"));

            var form = workflowGuid is null
                ? null
                : await (from f in dbContext.CaseWorkflowForm
                         join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                         where f.Guid == declaration.FormGuid && w.Guid == workflowGuid
                                                              && (f.Deleted == 0 || f.Deleted == null)
                                                              && f.Active == 1
                         orderby f.Id descending
                         select new { f.Id, f.Name }).FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (form is null)
            {
                return;
            }

            dto.StartFormId = form.Id;
            dto.StartFormName = form.Name;
        }

        private async Task<List<ProcessOfferDto>> ToDtosAsync(
            List<Data.Poco.ProcessOffer> rows, CancellationToken token)
        {
            var names = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                .NamesByKeysAsync([.. rows.Select(r => r.DefinitionKey)], token).ConfigureAwait(false);

            return [.. rows.Select(r => new ProcessOfferDto
            {
                Id = r.Id,
                DefinitionKey = r.DefinitionKey,
                DefinitionName = names.GetValueOrDefault(r.DefinitionKey),
                SortOrder = r.SortOrder
            })];
        }

        private async Task<bool> EntityExistsAsync(short kind, Guid entityGuid, CancellationToken token)
        {
            if (kind == ProcessOfferRepository.StatusKind)
            {
                return await (from f in dbContext.CaseWorkflowStatus
                              join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                              from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                  .DefaultIfEmpty()
                              where f.Guid == entityGuid && (f.Deleted == 0 || f.Deleted == null)
                                    && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                              select f.Id).AnyAsync(token).ConfigureAwait(false);
            }

            return await (from w in dbContext.CaseWorkflow
                          from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                              .DefaultIfEmpty()
                          where w.Guid == entityGuid && (w.Deleted == 0 || w.Deleted == null)
                                && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                          select w.Id).AnyAsync(token).ConfigureAwait(false);
        }

        private static short RequireKind(int entityKind)
        {
            if (entityKind is not ((int)ProcessBindingEntityKind.Status or (int)ProcessBindingEntityKind.Workflow))
            {
                throw new ValidationException("EntityKind must be 3 (case workflow status) or 4 (case workflow).");
            }

            return (short)entityKind;
        }

        private void Require(int[] required, string message)
        {
            if (!permissionValidation.ActiveUser || !permissionValidation.Validate(required))
            {
                throw new ForbiddenException(message, required);
            }
        }
    }
}
