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

using Jube.Service.Agent.Models;
using System.ComponentModel;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Query.GetApprovedBpmnProcessDefinitionNamesQuery;
using Jube.Data.Query.GetProcessBindingEntityNameQuery;
using Jube.Data.Query.GetProcessCaseByIdQuery;
using Jube.Data.Query.GetProcessVisibleCaseIdsQuery;
using Jube.Data.Repository;
using Jube.Dto.Repository.ProcessOffer;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessOffer.Models;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ProcessOffer
{
    public sealed class ProcessOfferService
    {
        public const int AdministerPermission = 85;
        public const int StartPermission = 82;
        public const int MaximumOffers = 20;
        public const string AnyWhenNoneSetting = "ProcessOfferAnyWhenNoneConfigured";

        private static readonly int[] administerPermissions = [AdministerPermission];
        private static readonly int[] startPermissions = [StartPermission];

        private readonly bool anyWhenNoneConfigured;
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessOfferService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, bool anyWhenNoneConfigured, ILog log, ILog auditLog,
            IServiceChangeBus serviceChangeBus, IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.anyWhenNoneConfigured = anyWhenNoneConfigured;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
        }

        public static IReadOnlyList<int> RequiredPermissions => administerPermissions;

        public static IReadOnlyList<int> StartPermissions => startPermissions;

        public static bool ReadAnyWhenNone(DynamicEnvironment.DynamicEnvironment? environment)
        {
            return string.Equals(environment?.AppSettings(AnyWhenNoneSetting), "True",
                StringComparison.OrdinalIgnoreCase);
        }

        public static Task<ProcessOfferService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            DynamicEnvironment.DynamicEnvironment? dynamicEnvironment = null,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), dynamicEnvironment, token);
        }

        internal static async Task<ProcessOfferService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            DynamicEnvironment.DynamicEnvironment? dynamicEnvironment = null,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessOfferResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessOffer.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessOfferResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessOffer.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessOfferResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessOfferService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                ReadAnyWhenNone(dynamicEnvironment), log, auditLog, serviceChangeBus, strings);
        }

        [Description("Lists the processes offered to people on one case workflow entity, in the order they are " +
                     "shown.")]
        [ServiceOperation("ProcessOfferListByEntity", OperationKind.Read, Idempotent = true)]
        public async Task<List<ProcessOfferDto>> ListAsync(
            [Description("Kind of entity: 1 case workflow form, 2 macro, 3 status, 4 case workflow, 5 action.")]
            int entityKind, [Description("Guid of the entity.")] Guid entityGuid, CancellationToken token = default)
        {
            using var op = OperationScope.Start("ProcessOffer", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("ProcessOffer.List", administerPermissions);

                var kind = RequireKind(entityKind);

                var rows = await new ProcessOfferRepository(dbContext, tenantRegistryId, userName)
                    .GetByEntityKindIdEntityGuidAsync(kind, entityGuid, token).ConfigureAwait(false);

                return await ToDtosAsync(rows, token).ConfigureAwait(false);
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
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ProcessOffer.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Replaces the whole list of processes offered on one case workflow entity with the keys " +
                     "given, in that order. Repeating the same list changes nothing more.")]
        [ServiceOperation("ProcessOfferReplace", OperationKind.Write, Idempotent = true)]
        public async Task<List<ProcessOfferDto>> ReplaceAsync(
            [Description("Kind of entity: 1 case workflow form, 2 macro, 3 status, 4 case workflow, 5 action.")]
            int entityKind, [Description("Guid of the entity.")] Guid entityGuid,
            [Description("The process definition keys to offer, in display order. An empty list offers none.")]
            IReadOnlyList<string?>? definitionKeys, CancellationToken token = default)
        {
            using var op = OperationScope.Start("ProcessOffer", "Replace", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("ProcessOffer.Replace", administerPermissions);

                var kind = RequireKind(entityKind);
                var keys = (definitionKeys ?? []).Select(k => k?.Trim() ?? string.Empty).ToList();

                if (keys.Count > MaximumOffers)
                {
                    throw Invalid("DefinitionKeys", ProcessOfferResources.OffersMaxCount, "DefinitionKeysMaximumCount",
                        MaximumOffers);
                }

                if (keys.Any(k => k.Length is 0 or > 64))
                {
                    throw Invalid("DefinitionKeys", ProcessOfferResources.DefinitionKeyLength, "DefinitionKeyLength");
                }

                if (keys.Distinct(StringComparer.Ordinal).Count() != keys.Count)
                {
                    throw Invalid("DefinitionKeys", ProcessOfferResources.DefinitionKeyDuplicate,
                        "DefinitionKeyDuplicate");
                }

                if (!await EntityExistsAsync(kind, entityGuid, token).ConfigureAwait(false))
                {
                    throw new NotFoundException(strings[kind == ProcessOfferRepository.StatusKind
                        ? ProcessOfferResources.CaseWorkflowStatusNotFound
                        : ProcessOfferResources.CaseWorkflowNotFound]);
                }

                var approved = (await new GetApprovedBpmnProcessDefinitionNamesQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(token).ConfigureAwait(false)).Select(a => a.DefinitionKey).ToHashSet();

                var unknown = keys.Where(k => !approved.Contains(k)).ToList();

                if (unknown.Count > 0)
                {
                    throw Invalid("DefinitionKeys", ProcessOfferResources.DefinitionKeysNotApproved,
                        "DefinitionKeysNotApproved", string.Join(", ", unknown));
                }

                var mistyped = (await new GetApprovedBpmnProcessDefinitionNamesQuery(dbContext, tenantRegistryId)
                        .ExecuteAsync(token).ConfigureAwait(false))
                    .Where(a => keys.Contains(a.DefinitionKey)
                                && !ProcessTypeRules.IsOffered(a.ProcessTypeId, ProcessOfferPlace.Case))
                    .Select(a => a.DefinitionKey).ToList();

                if (mistyped.Count > 0)
                {
                    throw Invalid("DefinitionKeys", ProcessOfferResources.ProcessTypeMismatch, "ProcessTypeMismatch",
                        string.Join(", ", mistyped));
                }

                var rows = await new ProcessOfferRepository(dbContext, tenantRegistryId, userName)
                    .ReplaceAsync(kind, entityGuid, keys, token).ConfigureAwait(false);

                return await ToDtosAsync(rows, token).ConfigureAwait(false);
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
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ProcessOffer.Replace: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the processes an analyst may start on one case, with the case form each collects " +
                     "when started, as the case page offers them.")]
        [ServiceOperation("ProcessOfferForCase", OperationKind.Read, Idempotent = true)]
        public async Task<List<ProcessOfferCaseDto>> ForCaseAsync(
            [Description("Numeric identifier of the case.")]
            int caseId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ProcessOffer", "ForCase", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("ProcessOffer.ForCase", startPermissions);

                var context = await FindCaseAsync(caseId, token).ConfigureAwait(false)
                              ?? throw new NotFoundException(strings[ProcessOfferResources.CaseNotFound]);

                return await OfferedAsync(context, token).ConfigureAwait(false);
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
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ProcessOffer.ForCase: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public async Task<CaseOfferContext?> FindCaseAsync(int caseId, CancellationToken token = default)
        {
            var row = await new GetProcessCaseByIdQuery(dbContext, tenantRegistryId).ExecuteAsync(caseId, token)
                .ConfigureAwait(false);

            if (row is not null
                && !(await new GetProcessVisibleCaseIdsQuery(dbContext, tenantRegistryId, userName)
                    .ExecuteAsync([caseId], token).ConfigureAwait(false)).Contains(caseId))
            {
                throw new NotFoundException(strings[ProcessOfferResources.CaseNotFound]);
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
            var approved = (await new GetApprovedBpmnProcessDefinitionNamesQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(token).ConfigureAwait(false))
                .Where(a => ProcessTypeRules.IsOffered(a.ProcessTypeId, ProcessOfferPlace.Case)).ToList();
            var names = approved.ToDictionary(a => a.DefinitionKey, a => a.Name, StringComparer.Ordinal);

            var offers = await new ProcessOfferRepository(dbContext, tenantRegistryId, userName)
                .ListForCaseAsync(context.StatusGuid, context.WorkflowGuid, token).ConfigureAwait(false);

            List<(string Key, string Name)> chosen = offers.Count > 0
                ?
                [
                    .. offers.Where(o => names.ContainsKey(o.DefinitionKey))
                        .Select(o => (o.DefinitionKey, names[o.DefinitionKey]))
                ]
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
                    .GetLastApprovedByProcessDefinitionIdAsync(definition.Id, token).ConfigureAwait(false);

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
                : await new CaseWorkflowFormRepository(dbContext, tenantRegistryId)
                    .GetLastByGuidCaseWorkflowGuidActiveOnlyAsync(declaration.FormGuid, workflowGuid.Value, token)
                    .ConfigureAwait(false);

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
                .GetNamesByDefinitionKeysAsync([.. rows.Select(r => r.DefinitionKey)], token).ConfigureAwait(false);

            return
            [
                .. rows.Select(r => new ProcessOfferDto
                {
                    Id = r.Id,
                    DefinitionKey = r.DefinitionKey,
                    DefinitionName = names.GetValueOrDefault(r.DefinitionKey),
                    SortOrder = r.SortOrder
                })
            ];
        }

        private async Task<bool> EntityExistsAsync(short kind, Guid entityGuid, CancellationToken token)
        {
            var entityKind = kind == ProcessOfferRepository.StatusKind
                ? ProcessBindingEntityKind.Status
                : ProcessBindingEntityKind.Workflow;

            return await new GetProcessBindingEntityNameQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(entityKind, entityGuid, token).ConfigureAwait(false) is not null;
        }

        private short RequireKind(int entityKind)
        {
            if (entityKind is not ((int)ProcessBindingEntityKind.Status or (int)ProcessBindingEntityKind.Workflow))
            {
                throw Invalid("EntityKind", ProcessOfferResources.EntityKindInvalid, "EntityKindInvalid");
            }

            return (short)entityKind;
        }

        private void EnsurePermitted(string op, int[] required)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(required))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", required)}]");
            }

            throw new ForbiddenException(strings[ProcessOfferResources.PermissionDenied], required);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"ProcessOffer: validation failed user={userName} props=[{propertyName}] code={errorCode}");
            }

            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(propertyName, string.Format(strings[resourceKey], arguments))
                {
                    ErrorCode = errorCode
                }
            ]));
        }
    }
}