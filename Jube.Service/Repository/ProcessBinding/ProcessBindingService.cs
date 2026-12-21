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
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Query.GetApprovedBpmnProcessDefinitionNamesQuery;
using Jube.Data.Query.GetProcessBindingEntityNameQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations;
using log4net;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json;
using BindingRow = Jube.Data.Poco.ProcessBinding;

namespace Jube.Service.Repository.ProcessBinding
{
    public sealed partial class ProcessBindingService
    {
        public const int AdministerPermission = 85;

        private static readonly int[] administerPermissions = [AdministerPermission];

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly ProcessBindingRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessBindingService(DbContext dbContext, string userName, int tenantRegistryId,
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
            repository = new ProcessBindingRepository(dbContext, tenantRegistryId, userName);
        }

        public static IReadOnlyList<int> RequiredPermissions => administerPermissions;

        public static Task<ProcessBindingService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessBindingService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessBindingResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessBinding.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessBindingResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessBinding.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessBindingResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessBindingService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log, auditLog,
                serviceChangeBus, strings);
        }

        [Description(
            "Lists the processes attached to case workflow forms, macros, statuses, workflows and actions, and the processes that take a model's approvals: which entity, which " +
            "process, whether it is enabled and how its variables are mapped. A workflow binding makes a process decide closing its cases. A binding is set up on the " +
            "entity itself and is elective. Read-only.")]
        [ServiceOperation("ProcessBindingList", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessBindingDto>> ListAsync(CancellationToken token = default)
        {
            return RunAsync("List", administerPermissions, async op =>
            {
                var rows = await repository.ListAsync(token).ConfigureAwait(false);
                var dtos = new List<ProcessBindingDto>();
                var names = await NamesAsync([.. rows.Select(r => r.DefinitionKey)], token).ConfigureAwait(false);

                foreach (var row in rows)
                {
                    dtos.Add(ToDto(row, await EntityNameAsync((ProcessBindingEntityKind)row.EntityKindId,
                        row.EntityGuid, token).ConfigureAwait(false) ?? string.Empty, names));
                }

                op.Rows(dtos.Count);

                return dtos;
            });
        }

        [Description(
            "Returns the process attached to one case workflow form, macro, status, workflow or action, or nothing when none is. " +
            "Read-only.")]
        [ServiceOperation("ProcessBindingGet", OperationKind.Read, Idempotent = true)]
        public Task<ProcessBindingDto?> GetAsync(
            [Description("1 form, 2 macro, 3 status, 4 case workflow, 5 action, 6 model.")]
            int entityKind,
            [Description("The guid of the form, macro, status, case workflow or action.")]
            Guid entityGuid,
            [Description(
                "0 for the process started by the entity; otherwise the decision a process takes: 1 close, 2 status move, 3 reopen, 4 hold release, 5 hold refusal, 6 form, 7 macro, 8 note, 9 approval of a model's changes.")]
            int decision,
            CancellationToken token = default)
        {
            return RunAsync("Get", administerPermissions, async op =>
            {
                RequireKind(entityKind);
                RequireDecision(entityKind, decision);

                var row = await repository.GetByEntityAsync((short)entityKind, entityGuid, (short)decision, token)
                    .ConfigureAwait(false);

                if (row is null)
                {
                    return null;
                }

                op.Entity(row.Id);

                return ToDto(row, await EntityNameAsync((ProcessBindingEntityKind)entityKind, entityGuid, token)
                    .ConfigureAwait(false) ?? string.Empty, await NamesAsync([row.DefinitionKey], token)
                    .ConfigureAwait(false));
            });
        }

        [Description("Lists the process bindings attached to one case workflow form, macro, status, action or " +
                     "case workflow, with their mode, process, variable mapping and whether each is enabled.")]
        [ServiceOperation("ProcessBindingListByEntityGuid", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessBindingDto>> ListByEntityGuidAsync(
            [Description("Guid of the form, macro, status, case workflow or action.")]
            Guid entityGuid,
            CancellationToken token = default)
        {
            return RunAsync("ListByEntity", administerPermissions, async op =>
            {
                var kind = await KindOfAsync(entityGuid, token).ConfigureAwait(false);

                if (kind is null)
                {
                    return [];
                }

                var rows = await repository.ListByEntityGuidAsync(entityGuid, token).ConfigureAwait(false);
                var name = await EntityNameAsync((ProcessBindingEntityKind)kind.Value, entityGuid, token)
                    .ConfigureAwait(false) ?? string.Empty;
                var names = await NamesAsync([.. rows.Select(r => r.DefinitionKey)], token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return rows.Select(row => ToDto(row, name, names)).ToList();
            });
        }

        [Description("Returns one process binding by its numeric identifier. Use ProcessBindingGet where you " +
                     "hold the entity and the decision rather than the id.")]
        [ServiceOperation("ProcessBindingGetById", OperationKind.Read, Idempotent = true)]
        public Task<ProcessBindingDto> GetByIdAsync(
            [Description("Numeric identifier of the binding.")]
            int id,
            CancellationToken token = default)
        {
            return RunAsync("GetById", administerPermissions, async op =>
            {
                var row = await repository.GetByIdAsync(id, token).ConfigureAwait(false)
                          ?? throw new NotFoundException(strings[ProcessBindingResources.BindingNotFound]);

                op.Entity(row.Id);

                return ToDto(row, await EntityNameAsync((ProcessBindingEntityKind)row.EntityKindId, row.EntityGuid,
                    token).ConfigureAwait(false) ?? string.Empty, await NamesAsync([row.DefinitionKey], token)
                    .ConfigureAwait(false));
            });
        }

        [Description("Permanently deletes one process binding, so the entity no longer starts or waits for a " +
                     "process. Processes already started are untouched.")]
        [ServiceOperation("ProcessBindingDeleteById", OperationKind.Delete, Destructive = true)]
        public Task<bool> DeleteByIdAsync(
            [Description("Numeric identifier of the binding.")]
            int id,
            CancellationToken token = default)
        {
            return RunAsync("DeleteById", administerPermissions, async op =>
            {
                var row = await repository.GetByIdAsync(id, token).ConfigureAwait(false)
                          ?? throw new NotFoundException(strings[ProcessBindingResources.BindingNotFound]);

                await RemoveAsync(row, op, token).ConfigureAwait(false);

                return true;
            });
        }

        [Description("Lists the decisions a binding on one entity can take (for example approve or reject on a " +
                     "form), with the numeric id each is saved under.")]
        [ServiceOperation("ProcessBindingListDecisions", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessBindingChoiceDto>> DecisionsForAsync(
            [Description("Guid of the form, macro, status, case workflow or action.")]
            Guid entityGuid,
            CancellationToken token = default)
        {
            return RunAsync("Decisions", administerPermissions, async _ =>
            {
                var kind = await KindOfAsync(entityGuid, token).ConfigureAwait(false);

                if (kind is null)
                {
                    return [];
                }

                return Enumerable.Range(0, 10)
                    .Where(decision => ProcessBindingCatalogue.Allows((ProcessBindingEntityKind)kind.Value, decision))
                    .Select(decision => new ProcessBindingChoiceDto
                    {
                        Id = decision,
                        Name = DecisionName(decision)
                    })
                    .ToList();
            });
        }

        [Description("Lists the approved processes a binding may start, by definition key, name and type.")]
        [ServiceOperation("ProcessBindingListProcesses", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessBindingProcessDto>> ProcessesAsync(CancellationToken token = default)
        {
            return RunAsync("Processes", administerPermissions, async _ =>
                await ApprovedProcessesAsync(null, token).ConfigureAwait(false));
        }

        [Description("Lists the approved processes that can be bound to one entity: approval processes for a model, " +
                     "case processes and processes with no type for a case workflow entity.")]
        [ServiceOperation("ProcessBindingListProcessesByEntityGuid", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessBindingProcessDto>> ProcessesByEntityGuidAsync(
            [Description("Guid of the form, macro, status, case workflow, action or model.")]
            Guid entityGuid,
            CancellationToken token = default)
        {
            return RunAsync("ProcessesByEntity", administerPermissions, async _ =>
            {
                var kind = await KindOfAsync(entityGuid, token).ConfigureAwait(false);

                return kind is null
                    ? []
                    : await ApprovedProcessesAsync(PlaceOf((ProcessBindingEntityKind)kind.Value), token)
                        .ConfigureAwait(false);
            });
        }

        private async Task<List<ProcessBindingProcessDto>> ApprovedProcessesAsync(
            ProcessOfferPlace? place, CancellationToken token)
        {
            var approved = await new GetApprovedBpmnProcessDefinitionNamesQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(token).ConfigureAwait(false);

            return
            [
                .. approved
                    .Where(item => place is null || ProcessTypeRules.IsOffered(item.ProcessTypeId, place.Value))
                    .Select(item => new ProcessBindingProcessDto
                    {
                        DefinitionKey = item.DefinitionKey,
                        Name = string.IsNullOrWhiteSpace(item.Name) ? item.DefinitionKey : item.Name,
                        ProcessTypeId = item.ProcessTypeId
                    })
            ];
        }

        private static ProcessOfferPlace PlaceOf(ProcessBindingEntityKind kind)
        {
            return kind == ProcessBindingEntityKind.Model
                ? ProcessOfferPlace.ModelApproval
                : ProcessOfferPlace.Case;
        }

        private async Task<int?> KindOfAsync(Guid guid, CancellationToken token)
        {
            foreach (var kind in new[]
                     {
                         ProcessBindingEntityKind.Model, ProcessBindingEntityKind.Workflow,
                         ProcessBindingEntityKind.Status, ProcessBindingEntityKind.Form,
                         ProcessBindingEntityKind.Macro, ProcessBindingEntityKind.Action,
                         ProcessBindingEntityKind.ReleaseHook
                     })
            {
                if (await EntityNameAsync(kind, guid, token).ConfigureAwait(false) is not null)
                {
                    return (int)kind;
                }
            }

            return null;
        }

        [Description("Creates a process binding, or updates the one whose id is given, so that using a case " +
                     "workflow entity (submitting a form, running a macro, moving into a status) starts a " +
                     "process or waits for its decision. The process named must have an approved version.")]
        [ServiceOperation("ProcessBindingSave", OperationKind.Write)]
        public Task<ProcessBindingDto> SaveAsync(
            [Description(
                "The binding: entity kind, entity guid, process definition key, mode, variable mapping, re-entrancy, enabled flag and, where the mode waits for a decision, the decision and completion policy. Leave the id empty to create.")]
            ProcessBindingDto request,
            [Description(
                "True to refuse when a binding already exists for the same entity and decision instead of updating it. Defaults to false.")]
            bool createOnly = false, CancellationToken token = default)
        {
            return RunAsync("Save", administerPermissions, async op =>
            {
                ArgumentNullException.ThrowIfNull(request);

                if (request.Id == 0)
                {
                    AdoptLegacyDurations(request);
                }

                var existingById = request.Id > 0
                    ? await repository.GetByIdAsync(request.Id, token).ConfigureAwait(false)
                      ?? throw new NotFoundException(strings[ProcessBindingResources.BindingNotFound])
                    : null;

                if (existingById is not null
                    && (existingById.EntityGuid != request.EntityGuid
                        || existingById.DecisionKindId != request.DecisionKindId))
                {
                    throw Invalid("EntityGuid", ProcessBindingResources.BindingIdentityFixed, "BindingIdentityFixed");
                }

                if (request.EntityKind == 0)
                {
                    request.EntityKind = await KindOfAsync(request.EntityGuid, token).ConfigureAwait(false)
                                         ?? throw Invalid("EntityGuid", ProcessBindingResources.EntityNotFound,
                                             "EntityNotFound");
                }

                RequireKind(request.EntityKind);

                var kind = (ProcessBindingEntityKind)request.EntityKind;

                if (createOnly)
                {
                    var allowed = Enumerable.Range(0, 10).Where(d => ProcessBindingCatalogue.Allows(kind, d)).ToList();

                    if (allowed.Count == 1)
                    {
                        request.DecisionKindId = allowed[0];
                    }

                    request.Mode = ProcessBindingCatalogue.Mode(request.DecisionKindId);
                }

                RequireDecision(request.EntityKind, request.DecisionKindId);

                var deciding = request.DecisionKindId != 0;

                if (request.Mode != ProcessBindingCatalogue.Mode(request.DecisionKindId))
                {
                    throw Invalid("Mode", deciding
                        ? ProcessBindingResources.ModeDeciding
                        : ProcessBindingResources.ModeStarting, "ModeInvalid");
                }

                if (deciding)
                {
                    if (request.CompletionPolicyId != 0)
                    {
                        throw Invalid("CompletionPolicyId", ProcessBindingResources.CompletionPolicyDeciding,
                            "CompletionPolicyDeciding");
                    }

                    if (request.RequiredApprovers is < 1 or > 10)
                    {
                        throw Invalid("RequiredApprovers", ProcessBindingResources.RequiredApproversRange,
                            "RequiredApproversRange");
                    }

                    if (request is { DecisionKindId: 9, ExpireAfterValue: not null })
                    {
                        throw Invalid("ExpireAfterValue", ProcessBindingResources.ApprovalDoesNotExpire,
                            "ApprovalDoesNotExpire");
                    }

                    if (request.DecisionKindId != 9 && !request.AllowOutside)
                    {
                        throw Invalid("AllowOutside", ProcessBindingResources.RefuseButtonsModelOnly,
                            "RefuseButtonsModelOnly");
                    }

                    RequireExpiry(request);
                }
                else
                {
                    if (request.RequiredApprovers != 1)
                    {
                        throw Invalid("RequiredApprovers", ProcessBindingResources.RequiredApproversDecidingOnly,
                            "RequiredApproversDecidingOnly");
                    }

                    if (request.ExpireAfterValue is not null)
                    {
                        throw Invalid("ExpireAfterValue", ProcessBindingResources.ExpireDecidingOnly,
                            "ExpireDecidingOnly");
                    }

                    if (request.CompletionPolicyId is not (0 or 1 or 2)
                        || (request.CompletionPolicyId == 2 && kind != ProcessBindingEntityKind.Status))
                    {
                        throw Invalid("CompletionPolicyId", ProcessBindingResources.CompletionPolicyInvalid,
                            "CompletionPolicyInvalid");
                    }
                }

                var key = request.DefinitionKey?.Trim() ?? string.Empty;

                if (key.Length is 0 or > 64)
                {
                    throw Invalid("DefinitionKey", ProcessBindingResources.DefinitionKeyLength, "DefinitionKeyLength");
                }

                var name = await EntityNameAsync(kind, request.EntityGuid, token).ConfigureAwait(false)
                           ?? throw Invalid("EntityGuid", ProcessBindingResources.EntityOfKindNotFound,
                               "EntityNotFound", ProcessBindingCatalogue.Name(kind).ToLowerInvariant());

                var eventKind = ProcessBindingCatalogue.EventKind(kind);
                var exposed = deciding ? [] : ProcessEventCatalogue.Variables(eventKind);
                var mapping = deciding
                    ? new Dictionary<string, string>()
                    : request.VariableMapping is { Count: > 0 }
                        ? request.VariableMapping
                        : exposed.ToDictionary(v => v, v => v);

                foreach (var (target, source) in mapping)
                {
                    if (!VariableName().IsMatch(target) ||
                        target.StartsWith("jube", StringComparison.OrdinalIgnoreCase))
                    {
                        throw Invalid("VariableMapping", ProcessBindingResources.VariableNameNotAllowed,
                            "VariableNameNotAllowed", target);
                    }

                    if (!exposed.Contains(source, StringComparer.Ordinal))
                    {
                        throw Invalid("VariableMapping", ProcessBindingResources.VariableSourceNotExposed,
                            "VariableSourceNotExposed", source, string.Join(", ", exposed));
                    }
                }

                var definition = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                                     .GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, key, token).ConfigureAwait(false)
                                 ?? throw Invalid("DefinitionKey", ProcessBindingResources.DefinitionKeyNotFound,
                                     "DefinitionKeyNotFound", key);

                if (definition.ProcessTypeId is { } type && !ProcessTypeRules.IsOffered(type, PlaceOf(kind)))
                {
                    throw Invalid("DefinitionKey", ProcessBindingResources.ProcessTypeMismatch, "ProcessTypeMismatch",
                        definition.DefinitionKey);
                }

                var approved = await new ProcessDefinitionVersionRepository(dbContext, userName)
                    .GetLastApprovedByProcessDefinitionIdAsync(definition.Id, token).ConfigureAwait(false);

                if (approved is null)
                {
                    throw new ConflictException(string.Format(strings[ProcessBindingResources.DefinitionNotApproved],
                        definition.DefinitionKey));
                }

                if (deciding)
                {
                    var topics = string.IsNullOrWhiteSpace(approved.TopicsJson)
                        ? []
                        : JsonConvert.DeserializeObject<List<string>>(approved.TopicsJson) ?? [];

                    var closing = request.DecisionKindId == 9
                        ? ProcessTopicCatalogue.ApprovalApprove
                        : ProcessTopicCatalogue.DecisionApply;

                    if (!topics.Contains(closing, StringComparer.Ordinal))
                    {
                        throw Invalid("DefinitionKey", ProcessBindingResources.ClosingStepMissing, "ClosingStepMissing",
                            definition.DefinitionKey, closing);
                    }
                }

                var existing = existingById ?? await repository.GetByEntityAsync((short)kind, request.EntityGuid,
                    (short)request.DecisionKindId, token).ConfigureAwait(false);

                if (existingById is null && existing is not null && createOnly)
                {
                    throw new ConflictException(strings[ProcessBindingResources.BindingAlreadyExists]);
                }

                var row = existing ?? new BindingRow
                {
                    EntityKindId = (short)kind,
                    EntityGuid = request.EntityGuid,
                    DecisionKindId = (short)request.DecisionKindId
                };

                row.DefinitionKey = definition.DefinitionKey;
                row.ModeId = ProcessBindingCatalogue.Mode(request.DecisionKindId);
                row.CompletionPolicyId = (short)request.CompletionPolicyId;
                row.ExpireAfterHours =
                    IntervalDuration.WholeHours(request.ExpireAfterInterval, request.ExpireAfterValue);
                row.ExpireAfterInterval = request.ExpireAfterInterval;
                row.ExpireAfterValue = request.ExpireAfterValue;
                row.RequiredApprovers = request.RequiredApprovers;
                row.AllowOutside = request.AllowOutside;
                row.VariableMappingJson = JsonConvert.SerializeObject(mapping);
                row.ReEntrant = request.ReEntrant;
                row.Enabled = request.Enabled;

                await using var transaction = await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

                if (existing is null)
                {
                    await repository.InsertAsync(row, token).ConfigureAwait(false);
                }
                else
                {
                    await repository.UpdateAsync(row, token).ConfigureAwait(false);
                }

                if (!deciding)
                {
                    await SyncHookAsync(row, kind, name, eventKind, token).ConfigureAwait(false);
                }

                await transaction.CommitAsync(token).ConfigureAwait(false);

                op.Entity(row.Id);
                op.Updated();

                return ToDto(row, name, await NamesAsync([row.DefinitionKey], token).ConfigureAwait(false));
            });
        }

        private void RequireExpiry(ProcessBindingDto request)
        {
            if (request.ExpireAfterValue is not { } value)
            {
                return;
            }

            var interval = request.ExpireAfterInterval;

            if (!IntervalDuration.Allowed(interval, "h", "d"))
            {
                throw Invalid("ExpireAfterInterval", ProcessBindingResources.DurationIntervalInvalid,
                    "ExpireAfterIntervalInvalid");
            }

            if (value < 1 || value > IntervalLimits.Max(interval))
            {
                throw Invalid("ExpireAfterValue", ProcessBindingResources.DurationValueOutOfRange,
                    "ExpireAfterValueOutOfRange", 1, IntervalLimits.Max(interval));
            }

            if (IntervalDuration.WholeHours(interval, value) is not (>= 1 and <= 8760))
            {
                throw Invalid("ExpireAfterValue", ProcessBindingResources.ExpireAfterHoursRange,
                    "ExpireAfterHoursRange");
            }
        }

        private static void AdoptLegacyDurations(ProcessBindingDto model)
        {
            if (model.ExpireAfterValue is not null ||
                IntervalDuration.FromHours(model.ExpireAfterHours) is not { } expireAfter)
            {
                return;
            }

            model.ExpireAfterInterval = expireAfter.Interval;
            model.ExpireAfterValue = expireAfter.Value;
        }

        public Task<bool> DeleteAsync(
            int entityKind, Guid entityGuid, int decision, CancellationToken token = default)
        {
            return RunAsync("Delete", administerPermissions, async op =>
            {
                RequireKind(entityKind);
                RequireDecision(entityKind, decision);

                var row = await repository.GetByEntityAsync((short)entityKind, entityGuid, (short)decision, token)
                    .ConfigureAwait(false);

                if (row is null)
                {
                    return false;
                }

                await RemoveAsync(row, op, token).ConfigureAwait(false);

                return true;
            });
        }

        private async Task RemoveAsync(BindingRow row, OperationScope op, CancellationToken token)
        {
            await using var transaction = await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

            await new ProcessHookRepository(dbContext, tenantRegistryId, userName)
                .DeleteByBindingIdAsync(row.Id, token).ConfigureAwait(false);
            await repository.DeleteAsync(row.Id, token).ConfigureAwait(false);

            await transaction.CommitAsync(token).ConfigureAwait(false);

            op.Entity(row.Id);
            op.Deleted();
        }

        private async Task SyncHookAsync(BindingRow binding, ProcessBindingEntityKind kind, string entityName,
            ProcessEventKind eventKind, CancellationToken token)
        {
            var hooks = new ProcessHookRepository(dbContext, tenantRegistryId, userName);
            var hookName = $"{ProcessBindingCatalogue.Name(kind)}: {entityName}";

            if (hookName.Length > 100)
            {
                hookName = hookName[..100];
            }

            var hook = await hooks.GetByBindingIdAsync(binding.Id, token).ConfigureAwait(false);

            var isNew = hook is null;

            hook ??= new Jube.Data.Poco.ProcessHook();
            hook.Name = hookName;
            hook.EventKindId = (short)eventKind;
            hook.ScopeId = null;
            hook.ModeId = (short)ProcessHookMode.Start;
            hook.DefinitionKey = binding.DefinitionKey;
            hook.MessageName = null;
            hook.VariableMappingJson = binding.VariableMappingJson;
            hook.ReEntrant = binding.ReEntrant;
            hook.Enabled = binding.Enabled;
            hook.DedupePerBusinessKey = false;
            hook.MaxStartsPerMinute = 600;
            hook.MaxConcurrentInstances = 1000;
            hook.BindingId = binding.Id;
            hook.CompletionPolicyId = binding.CompletionPolicyId;

            if (isNew)
            {
                await hooks.InsertAsync(hook, token).ConfigureAwait(false);
            }
            else
            {
                await hooks.UpdateAsync(hook, token).ConfigureAwait(false);
            }
        }

        private Task<string?> EntityNameAsync(ProcessBindingEntityKind kind, Guid guid, CancellationToken token)
        {
            return new GetProcessBindingEntityNameQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(kind, guid, token);
        }

        private void RequireKind(int entityKind)
        {
            if (!ProcessBindingCatalogue.IsDeclared((ProcessBindingEntityKind)entityKind))
            {
                throw Invalid("EntityKind", ProcessBindingResources.EntityKindInvalid, "EntityKindInvalid");
            }
        }

        private void RequireDecision(int entityKind, int decision)
        {
            if (!ProcessBindingCatalogue.Allows((ProcessBindingEntityKind)entityKind, decision))
            {
                throw Invalid("DecisionKindId", ProcessBindingResources.DecisionNotAvailable, "DecisionNotAvailable",
                    decision);
            }
        }

        private Task<Dictionary<string, string>> NamesAsync(IReadOnlyCollection<string> keys, CancellationToken token)
        {
            return new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                .GetNamesByDefinitionKeysAsync(keys, token);
        }

        private static string DecisionName(int decision)
        {
            var member = Enum.GetName((ProcessBindingDecisionKind)decision);

            return member is null
                ? decision.ToString(CultureInfo.InvariantCulture)
                : typeof(ProcessBindingDecisionKind).GetField(member)!.GetCustomAttribute<DescriptionAttribute>()!
                    .Description;
        }

        private static ProcessBindingDto ToDto(
            BindingRow row, string entityName, IReadOnlyDictionary<string, string> definitionNames)
        {
            return new ProcessBindingDto
            {
                Id = row.Id,
                EntityKind = row.EntityKindId,
                EntityGuid = row.EntityGuid,
                EntityName = entityName,
                DefinitionKey = row.DefinitionKey,
                Mode = row.ModeId,
                DecisionKindId = row.DecisionKindId,
                CompletionPolicyId = row.CompletionPolicyId,
                ExpireAfterHours = row.ExpireAfterHours,
                ExpireAfterInterval = row.ExpireAfterValue is null
                    ? IntervalDuration.FromHours(row.ExpireAfterHours)?.Interval ?? row.ExpireAfterInterval ?? "h"
                    : row.ExpireAfterInterval,
                ExpireAfterValue = row.ExpireAfterValue ?? IntervalDuration.FromHours(row.ExpireAfterHours)?.Value,
                RequiredApprovers = row.RequiredApprovers,
                AllowOutside = row.AllowOutside,
                VariableMapping = ProcessEventVariables.ParseMapping(row.VariableMappingJson)
                    .ToDictionary(pair => pair.Key, pair => pair.Value),
                ReEntrant = row.ReEntrant,
                Enabled = row.Enabled,
                DefinitionName = definitionNames.GetValueOrDefault(row.DefinitionKey)
            };
        }

        private async Task<T> RunAsync<T>(string operation, int[] required, Func<OperationScope, Task<T>> action)
        {
            using var op = OperationScope.Start("ProcessBinding", operation, userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"ProcessBinding.{operation}", required);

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
                log.Error($"ProcessBinding.{operation}: unexpected failure user={userName}", ex);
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

            throw new ForbiddenException(strings[ProcessBindingResources.PermissionDenied], required);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"ProcessBinding: validation failed user={userName} props=[{propertyName}] code={errorCode}");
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