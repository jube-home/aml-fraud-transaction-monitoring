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

using System.ComponentModel;
using System.Text.RegularExpressions;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Query.GetApprovedBpmnProcessDefinitionNamesQuery;
using Jube.Data.Repository;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Dto.Repository.ProcessHook;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.ProcessHook;
using log4net;
using Microsoft.Extensions.Localization;
using HookRow = Jube.Data.Poco.ProcessHook;

namespace Jube.Service.Repository.ProcessHook
{
    public sealed partial class ProcessHookService
    {
        public const int AdministerPermission = 85;
        public const int MaximumNameCharacters = ProcessHookDtoValidator.MaximumNameCharacters;

        private static readonly int[] administerPermissions = [AdministerPermission];

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly ProcessHookRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessHookService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.strings = strings;
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            repository = new ProcessHookRepository(dbContext, tenantRegistryId, userName);
        }

        public static IReadOnlyList<int> RequiredPermissions => administerPermissions;

        public static Task<ProcessHookService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessHookService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessHookResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessHook.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessHookResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessHook.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessHookResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessHookService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log, auditLog,
                serviceChangeBus, strings);
        }

        [Description(
            "Lists the platform events a case event can listen to and the variables each event exposes to the process it starts. Read-only.")]
        [ServiceOperation("ProcessHookListEvents", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessHookEventDto>> ListEventsAsync(CancellationToken token = default)
        {
            return RunAsync("ListEvents", administerPermissions, _ => Task.FromResult(ProcessEventCatalogue.Kinds
                .Select(kind => new ProcessHookEventDto
                {
                    Kind = (int)kind,
                    Name = ProcessEventCatalogue.Name(kind),
                    Variables = [.. ProcessEventCatalogue.Variables(kind)]
                }).ToList()));
        }

        [Description(
            "Lists the case events: which event starts which process, the variable mapping, whether it is enabled, and its start rate and concurrency caps. Read-only.")]
        [ServiceOperation("ProcessHookList", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessHookDto>> ListAsync(CancellationToken token = default)
        {
            return RunAsync("List", administerPermissions, async op =>
            {
                var rows = await repository.ListAsync(token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return await ToDtosAsync(rows, token).ConfigureAwait(false);
            });
        }

        [Description(
            "Lists the approved processes a case event can start or wake: case processes and processes with no type.")]
        [ServiceOperation("ProcessHookListProcesses", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessBindingProcessDto>> ProcessesAsync(CancellationToken token = default)
        {
            return RunAsync("Processes", administerPermissions, async op =>
            {
                var approved = await new GetApprovedBpmnProcessDefinitionNamesQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(token).ConfigureAwait(false);

                var offered = approved
                    .Where(item => ProcessTypeRules.IsOffered(item.ProcessTypeId, ProcessOfferPlace.Case))
                    .Select(item => new ProcessBindingProcessDto
                    {
                        DefinitionKey = item.DefinitionKey,
                        Name = string.IsNullOrWhiteSpace(item.Name) ? item.DefinitionKey : item.Name,
                        ProcessTypeId = item.ProcessTypeId
                    }).ToList();

                op.Rows(offered.Count);

                return offered;
            });
        }

        [Description("Lists the case events of one case workflow: those that belong to it and the older ones that " +
                     "apply to every case workflow. Read-only.")]
        [ServiceOperation("ProcessHookListByCaseWorkflowId", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessHookDto>> ListByCaseWorkflowIdAsync(
            [Description("Numeric identifier of the case workflow.")]
            int caseWorkflowId,
            CancellationToken token = default)
        {
            return RunAsync("ListByCaseWorkflowId", administerPermissions, async op =>
            {
                if (await new CaseWorkflowRepository(dbContext, tenantRegistryId)
                        .GetByIdAsync(caseWorkflowId, token).ConfigureAwait(false) is null)
                {
                    return [];
                }

                var rows = await repository.GetByCaseWorkflowIdUnboundOrderByNameAsync(caseWorkflowId,
                    (short)ProcessEventKind.ProcessTaskOverdue, token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return await ToDtosAsync(rows, token).ConfigureAwait(false);
            });
        }

        [Description("Returns one case event: the platform event it listens to, its case workflow, whether it starts " +
                     "a new instance or correlates a message into a waiting one, and the variable mapping.")]
        [ServiceOperation("ProcessHookGet", OperationKind.Read, Idempotent = true)]
        public Task<ProcessHookDto> GetAsync(
            [Description("Numeric identifier of the case event, from ProcessHookList.")]
            int id,
            CancellationToken token = default)
        {
            return RunAsync("Get", administerPermissions, async op =>
            {
                var row = await RequireAsync(id, token).ConfigureAwait(false);

                op.Entity(row.Id);

                return (await ToDtosAsync([row], token).ConfigureAwait(false))[0];
            });
        }

        [Description("Creates a case event, or updates the one whose id is given, so that a platform event " +
                     "(a case created, a status changed and so on) starts a process or correlates a message " +
                     "into one that is waiting. The process named must have an approved version. A case workflow is required on create and is fixed afterwards.")]
        [ServiceOperation("ProcessHookSave", OperationKind.Write)]
        public Task<ProcessHookDto> SaveAsync(
            [Description(
                "The case event: name, event kind, case workflow id (required on create, fixed afterwards), mode (1 starts a new instance, 2 correlates a message), the process definition key, the message name for mode 2, the variable mapping and whether it is enabled. Leave the id empty to create.")]
            ProcessHookDto request,
            CancellationToken token = default)
        {
            return RunAsync("Save", administerPermissions, async op =>
            {
                var stored = request.Id == 0
                    ? null
                    : await RequireAsync(request.Id, token).ConfigureAwait(false);

                if (stored is not null)
                {
                    if (stored.BindingId is not null)
                    {
                        throw new ConflictException(strings[ProcessHookResources.ManagedByBindingChange]);
                    }

                    if (request.EventKind != stored.EventKindId)
                    {
                        throw Invalid("EventKind", ProcessHookResources.EventKindFixed, "EventKindFixed");
                    }

                    request.ScopeId = stored.ScopeId;
                }

                await ValidateAsync(request, token).ConfigureAwait(false);

                if (stored is null)
                {
                    await RequireCaseWorkflowAsync(request, token).ConfigureAwait(false);
                }

                HookRow row;

                if (request.Id == 0)
                {
                    row = new HookRow();
                    Apply(row, request);
                    row = await repository.InsertAsync(row, token).ConfigureAwait(false);
                    op.Created();
                }
                else
                {
                    row = stored!;
                    Apply(row, request);
                    await repository.UpdateAsync(row, token).ConfigureAwait(false);
                    op.Updated();
                }

                op.Entity(row.Id);

                return (await ToDtosAsync([row], token).ConfigureAwait(false))[0];
            });
        }

        [Description("Permanently deletes a case event, so the event no longer starts or correlates a " +
                     "process. Instances already started are untouched.")]
        [ServiceOperation("ProcessHookDelete", OperationKind.Delete, Destructive = true)]
        public Task DeleteAsync(
            [Description("Numeric identifier of the case event, from ProcessHookList.")]
            int id,
            CancellationToken token = default)
        {
            return RunAsync("Delete", administerPermissions, async op =>
            {
                if ((await RequireAsync(id, token).ConfigureAwait(false)).BindingId is not null)
                {
                    throw new ConflictException(strings[ProcessHookResources.ManagedByBindingRemove]);
                }

                await RequireAsync(id, token).ConfigureAwait(false);
                await repository.DeleteAsync(id, token).ConfigureAwait(false);

                op.Entity(id);
                op.Deleted();

                return true;
            });
        }

        private async Task ValidateAsync(ProcessHookDto request, CancellationToken token)
        {
            var name = request.Name?.Trim() ?? string.Empty;

            if (name.Length is 0 or > MaximumNameCharacters)
            {
                throw Invalid("Name", ProcessHookResources.NameLength, "NameLength", MaximumNameCharacters);
            }

            if (request.Description is { Length: > ProcessHookDtoValidator.MaximumDescriptionCharacters })
            {
                throw Invalid("Description", ProcessHookResources.DescriptionMaxLength, "DescriptionMaximumLength",
                    ProcessHookDtoValidator.MaximumDescriptionCharacters);
            }

            var kind = (ProcessEventKind)request.EventKind;

            if (!ProcessEventCatalogue.IsDeclared(kind))
            {
                throw Invalid("EventKind", ProcessHookResources.EventKindInvalid, "EventKindInvalid");
            }

            if (request.Mode is not (1 or 2))
            {
                throw Invalid("Mode", ProcessHookResources.ModeInvalid, "ModeInvalid");
            }

            if (request.Mode == (int)ProcessHookMode.Correlate
                && (string.IsNullOrWhiteSpace(request.MessageName) || request.MessageName.Trim().Length >
                    ProcessHookDtoValidator.MaximumMessageNameCharacters))
            {
                throw Invalid("MessageName", ProcessHookResources.MessageNameRequired, "MessageNameLength",
                    ProcessHookDtoValidator.MaximumMessageNameCharacters);
            }

            if (request.MaxStartsPerMinute is < 1 or > ProcessHookDtoValidator.MaximumStartsPerMinute)
            {
                throw Invalid("MaxStartsPerMinute", ProcessHookResources.MaxStartsPerMinuteRange,
                    "MaxStartsPerMinuteRange", ProcessHookDtoValidator.MaximumStartsPerMinute);
            }

            if (request.MaxConcurrentInstances is < 1 or > ProcessHookDtoValidator.MaximumConcurrentInstances)
            {
                throw Invalid("MaxConcurrentInstances", ProcessHookResources.MaxConcurrentInstancesRange,
                    "MaxConcurrentInstancesRange", ProcessHookDtoValidator.MaximumConcurrentInstances);
            }

            if (request.CompletionPolicy is not (0 or 1))
            {
                throw Invalid("CompletionPolicy", ProcessHookResources.CompletionPolicyInvalid,
                    "CompletionPolicyInvalid");
            }

            if (request.CompletionPolicy != 0 && request.Mode != (int)ProcessHookMode.Start)
            {
                throw Invalid("CompletionPolicy", ProcessHookResources.CompletionPolicyStartOnly,
                    "CompletionPolicyStartOnly");
            }

            var exposed = ProcessEventCatalogue.Variables(kind);

            foreach (var (target, source) in request.VariableMapping ?? [])
            {
                if (!VariableName().IsMatch(target) || target.StartsWith("jube", StringComparison.OrdinalIgnoreCase))
                {
                    throw Invalid("VariableMapping", ProcessHookResources.VariableNameNotAllowed,
                        "VariableNameNotAllowed", target);
                }

                if (!exposed.Contains(source, StringComparer.Ordinal))
                {
                    throw Invalid("VariableMapping", ProcessHookResources.VariableSourceNotExposed,
                        "VariableSourceNotExposed", source, string.Join(", ", exposed));
                }
            }

            var definition = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                .GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, request.DefinitionKey?.Trim() ?? string.Empty, token)
                .ConfigureAwait(false);

            if (definition is null)
            {
                throw Invalid("DefinitionKey", ProcessHookResources.DefinitionKeyNotFound, "DefinitionKeyNotFound",
                    request.DefinitionKey ?? string.Empty);
            }

            var place = kind == ProcessEventKind.ActivationRuleMatched
                ? ProcessOfferPlace.ActivationRule
                : ProcessOfferPlace.Case;

            if (definition.ProcessTypeId is { } type && !ProcessTypeRules.IsOffered(type, place))
            {
                throw Invalid("DefinitionKey", ProcessHookResources.ProcessTypeMismatch, "ProcessTypeMismatch",
                    definition.DefinitionKey);
            }

            var approved = await new ProcessDefinitionVersionRepository(dbContext, userName)
                .GetLastApprovedByProcessDefinitionIdAsync(definition.Id, token).ConfigureAwait(false);

            if (approved is null)
            {
                throw new ConflictException(string.Format(strings[ProcessHookResources.DefinitionNotApproved],
                    definition.DefinitionKey));
            }
        }

        private async Task RequireCaseWorkflowAsync(ProcessHookDto request, CancellationToken token)
        {
            if ((ProcessEventKind)request.EventKind == ProcessEventKind.ActivationRuleMatched)
            {
                throw Invalid("EventKind", ProcessHookResources.EventSetOnActivationRule, "EventSetOnActivationRule");
            }

            if (request.ScopeId is not { } caseWorkflowId)
            {
                throw Invalid("ScopeId", ProcessHookResources.CaseWorkflowRequired, "CaseWorkflowRequired");
            }

            if (await new CaseWorkflowRepository(dbContext, tenantRegistryId)
                    .GetByIdAsync(caseWorkflowId, token).ConfigureAwait(false) is null)
            {
                throw Invalid("ScopeId", ProcessHookResources.CaseWorkflowNotFound, "CaseWorkflowNotFound");
            }
        }

        private static void Apply(HookRow row, ProcessHookDto request)
        {
            row.Name = request.Name?.Trim() ?? string.Empty;
            row.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            row.EventKindId = (short)request.EventKind;
            row.ScopeId = request.ScopeId;
            row.ModeId = (short)request.Mode;
            row.DefinitionKey = request.DefinitionKey?.Trim() ?? string.Empty;
            row.MessageName = request.Mode == (int)ProcessHookMode.Correlate ? request.MessageName!.Trim() : null;
            row.VariableMappingJson = request.VariableMapping is { Count: > 0 }
                ? Newtonsoft.Json.JsonConvert.SerializeObject(request.VariableMapping)
                : null;
            row.ReEntrant = request.ReEntrant;
            row.Enabled = request.Enabled;
            row.DedupePerBusinessKey = request.DedupePerBusinessKey;
            row.MaxStartsPerMinute = request.MaxStartsPerMinute;
            row.MaxConcurrentInstances = request.MaxConcurrentInstances;
            row.CompletionPolicyId = (short)request.CompletionPolicy;
        }

        private async Task<List<ProcessHookDto>> ToDtosAsync(IReadOnlyCollection<HookRow> rows, CancellationToken token)
        {
            var names = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                .GetNamesByDefinitionKeysAsync([.. rows.Select(r => r.DefinitionKey)], token).ConfigureAwait(false);

            return
            [
                .. rows.Select(row =>
                {
                    var dto = ToDto(row);

                    dto.DefinitionName = names.GetValueOrDefault(row.DefinitionKey);
                    dto.AppliesTo = strings[dto.AllWorkflows
                        ? ProcessHookResources.AppliesToEveryCaseWorkflow
                        : ProcessHookResources.AppliesToThisCaseWorkflow];

                    return dto;
                })
            ];
        }

        private static ProcessHookDto ToDto(HookRow row)
        {
            return new ProcessHookDto
            {
                Id = row.Id,
                Name = row.Name,
                Description = row.Description,
                EventKind = row.EventKindId,
                ScopeId = row.ScopeId,
                Mode = row.ModeId,
                DefinitionKey = row.DefinitionKey,
                MessageName = row.MessageName,
                VariableMapping = ProcessEventVariables.ParseMapping(row.VariableMappingJson)
                    .ToDictionary(pair => pair.Key, pair => pair.Value),
                ReEntrant = row.ReEntrant,
                Enabled = row.Enabled,
                DedupePerBusinessKey = row.DedupePerBusinessKey,
                MaxStartsPerMinute = row.MaxStartsPerMinute,
                MaxConcurrentInstances = row.MaxConcurrentInstances,
                CompletionPolicy = row.CompletionPolicyId,
                ManagedByBinding = row.BindingId is not null,
                AllWorkflows = row.ScopeId is null && row.BindingId is null
            };
        }

        private async Task<HookRow> RequireAsync(int id, CancellationToken token)
        {
            return await repository.GetByIdAsync(id, token).ConfigureAwait(false)
                   ?? throw new NotFoundException(string.Format(strings[ProcessHookResources.HookNotFound], id));
        }

        private async Task<T> RunAsync<T>(string operation, int[] required, Func<OperationScope, Task<T>> action)
        {
            using var op = OperationScope.Start("ProcessHook", operation, userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"ProcessHook.{operation}", required);

                return await action(op).ConfigureAwait(false);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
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
                log.Error($"ProcessHook.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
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

            throw new ForbiddenException(strings[ProcessHookResources.PermissionDenied], required);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"ProcessHook: validation failed user={userName} props=[{propertyName}] code={errorCode}");
            }

            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(propertyName, string.Format(strings[resourceKey], arguments))
                {
                    ErrorCode = errorCode
                }
            ]));
        }

        [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]{0,63}$")]
        private static partial Regex VariableName();
    }
}