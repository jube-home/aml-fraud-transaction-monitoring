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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Observability;
using Jube.Service.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Newtonsoft.Json;
using BindingRow = Jube.Data.Poco.ProcessBinding;

namespace Jube.Service.Repository.ProcessBinding
{
    public sealed class ProcessBindingService
    {
        public const int AdministerPermission = 85;

        private static readonly int[] administerPermissions = [AdministerPermission];
        private static readonly Regex variableName = new("^[A-Za-z][A-Za-z0-9_]{0,63}$", RegexOptions.Compiled);

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly ProcessBindingRepository repository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessBindingService(
            DbContext dbContext, string userName, int tenantRegistryId, PermissionValidation permissionValidation,
            ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus)
        {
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

        public static Task<ProcessBindingService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, serviceChangeBus, LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessBindingService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessBindingService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus);
        }

        [Description("Lists the processes attached to case workflow forms, macros, statuses, workflows and actions, and the processes that take a model's approvals: which entity, which " +
                     "process, whether it is enabled and how its variables are mapped. A workflow binding makes a process decide closing its cases. A binding is set up on the " +
                     "entity itself and is elective. Read-only.")]
        [ServiceOperation("ProcessBindingList", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessBindingDto>> ListAsync(CancellationToken token = default)
        {
            return RunAsync("List", administerPermissions, async op =>
            {
                var rows = await repository.ListAsync(token).ConfigureAwait(false);
                var dtos = new List<ProcessBindingDto>();
                var names = await NamesAsync(rows.Select(r => r.DefinitionKey).ToList(), token).ConfigureAwait(false);

                foreach (var row in rows)
                {
                    dtos.Add(ToDto(row, await EntityNameAsync((ProcessBindingEntityKind)row.EntityKindId,
                        row.EntityGuid, token).ConfigureAwait(false) ?? string.Empty, names));
                }

                op.Rows(dtos.Count);

                return dtos;
            });
        }

        [Description("Returns the process attached to one case workflow form, macro, status, workflow or action, or nothing when none is. " +
                     "Read-only.")]
        [ServiceOperation("ProcessBindingGet", OperationKind.Read, Idempotent = true)]
        public Task<ProcessBindingDto?> GetAsync(
            [Description("1 form, 2 macro, 3 status, 4 case workflow, 5 action, 6 model.")] int entityKind,
            [Description("The guid of the form, macro, status, case workflow or action.")] Guid entityGuid,
            [Description("0 for the process started by the entity; otherwise the decision a process takes: 1 close, 2 status move, 3 reopen, 4 hold release, 5 hold refusal, 6 form, 7 macro, 8 note, 9 approval of a model's changes.")] int decision,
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

        public Task<ProcessBindingDto> SaveAsync(ProcessBindingDto request, CancellationToken token = default)
        {
            return RunAsync("Save", administerPermissions, async op =>
            {
                ArgumentNullException.ThrowIfNull(request);
                RequireKind(request.EntityKind);

                var kind = (ProcessBindingEntityKind)request.EntityKind;

                RequireDecision(request.EntityKind, request.Decision);

                var deciding = request.Decision != 0;

                if (request.Mode != ProcessBindingCatalogue.Mode(request.Decision))
                {
                    throw new ValidationException(deciding
                        ? "Mode 2 is the only mode for a process that decides: set Decision to the action it decides."
                        : "Mode 1 is the only mode for a process that starts when the entity is used.");
                }

                if (deciding)
                {
                    if (request.CompletionPolicy != 0)
                    {
                        throw new ValidationException("A process that decides cannot also hold the case: CompletionPolicy must be 0.");
                    }

                    if (request.RequiredApprovers is < 1 or > 10)
                    {
                        throw new ValidationException("RequiredApprovers must be from 1 to 10.");
                    }

                    if (request.Decision == 9 && request.ExpireAfterHours is not null)
                    {
                        throw new ValidationException("An approval does not expire: ExpireAfterHours must be empty.");
                    }

                    if (request.Decision != 9 && !request.AllowOutside)
                    {
                        throw new ValidationException("Only the approval of a model's changes can refuse the ordinary Approve and Reject buttons.");
                    }

                    if (request.ExpireAfterHours is not null and (< 1 or > 8760))
                    {
                        throw new ValidationException("ExpireAfterHours must be from 1 to 8760 (one year), or empty.");
                    }
                }
                else
                {
                    if (request.RequiredApprovers != 1)
                    {
                        throw new ValidationException("Only a process that decides needs approvers: RequiredApprovers must be 1.");
                    }

                    if (request.ExpireAfterHours is not null)
                    {
                        throw new ValidationException("Only a process that decides can expire: ExpireAfterHours must be empty.");
                    }

                    if (request.CompletionPolicy is not (0 or 1 or 2)
                        || (request.CompletionPolicy == 2 && kind != ProcessBindingEntityKind.Status))
                    {
                        throw new ValidationException(
                            "CompletionPolicy must be 0 (nothing) or 1 (the case may not be closed while the process runs); " +
                            "a status binding may also use 2 (the case may not leave the status).");
                    }
                }

                var key = request.DefinitionKey?.Trim() ?? string.Empty;

                if (key.Length is 0 or > 64)
                {
                    throw new ValidationException("DefinitionKey must be 1 to 64 characters.");
                }

                var name = await EntityNameAsync(kind, request.EntityGuid, token).ConfigureAwait(false)
                           ?? throw new ValidationException(
                               $"There is no such {ProcessBindingCatalogue.Name(kind).ToLowerInvariant()} in this tenant.");

                var eventKind = ProcessBindingCatalogue.EventKind(kind);
                var exposed = deciding ? [] : ProcessEventCatalogue.Variables(eventKind);
                var mapping = deciding
                    ? new Dictionary<string, string>()
                    : request.VariableMapping is { Count: > 0 }
                        ? request.VariableMapping
                        : exposed.ToDictionary(v => v, v => v);

                foreach (var (target, source) in mapping)
                {
                    if (!variableName.IsMatch(target) || target.StartsWith("jube", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new ValidationException($"The mapped variable name '{target}' is not allowed.");
                    }

                    if (!exposed.Contains(source, StringComparer.Ordinal))
                    {
                        throw new ValidationException(
                            $"The event does not expose '{source}'. It exposes: {string.Join(", ", exposed)}.");
                    }
                }

                var definition = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                    .GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, key, token).ConfigureAwait(false)
                                 ?? throw new ValidationException($"There is no process with the key '{key}'.");

                var approved = await new ProcessDefinitionVersionRepository(dbContext, userName)
                    .GetLatestApprovedAsync(definition.Id, token).ConfigureAwait(false);

                if (approved is null)
                {
                    throw new ConflictException(
                        $"The process '{definition.DefinitionKey}' has no approved version, so it cannot be attached.");
                }

                if (deciding)
                {
                    var topics = string.IsNullOrWhiteSpace(approved.TopicsJson)
                        ? []
                        : JsonConvert.DeserializeObject<List<string>>(approved.TopicsJson) ?? [];

                    var closing = request.Decision == 9
                        ? ProcessTopicCatalogue.ApprovalApprove
                        : ProcessTopicCatalogue.DecisionApply;

                    if (!topics.Contains(closing, StringComparer.Ordinal))
                    {
                        throw new ValidationException(
                            $"The process '{definition.DefinitionKey}' never reaches a {closing} " +
                            "step, so a request sent to it could never be carried out.");
                    }
                }

                var existing = await repository.GetByEntityAsync((short)kind, request.EntityGuid,
                    (short)request.Decision, token).ConfigureAwait(false);

                var row = existing ?? new BindingRow
                {
                    EntityKindId = (short)kind,
                    EntityGuid = request.EntityGuid,
                    DecisionKindId = (short)request.Decision
                };

                row.DefinitionKey = definition.DefinitionKey;
                row.ModeId = ProcessBindingCatalogue.Mode(request.Decision);
                row.CompletionPolicyId = (short)request.CompletionPolicy;
                row.ExpireAfterHours = request.ExpireAfterHours;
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

                await using var transaction = await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

                await dbContext.ProcessHook
                    .Where(w => w.TenantRegistryId == tenantRegistryId && w.BindingId == row.Id && w.Deleted == 0)
                    .Set(s => s.Deleted, (byte)1)
                    .Set(s => s.DeletedDate, DateTime.UtcNow)
                    .Set(s => s.DeletedUser, userName)
                    .UpdateAsync(token).ConfigureAwait(false);
                await repository.DeleteAsync(row.Id, token).ConfigureAwait(false);

                await transaction.CommitAsync(token).ConfigureAwait(false);

                op.Entity(row.Id);
                op.Deleted();

                return true;
            });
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

            var hook = await dbContext.ProcessHook
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.BindingId == binding.Id && w.Deleted == 0)
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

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

        private async Task<string?> EntityNameAsync(ProcessBindingEntityKind kind, Guid guid, CancellationToken token)
        {
            switch (kind)
            {
                case ProcessBindingEntityKind.Form:
                    return await (from f in dbContext.CaseWorkflowForm
                                  join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                                  from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                      .DefaultIfEmpty()
                                  where f.Guid == guid && (f.Deleted == 0 || f.Deleted == null)
                                        && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                  orderby f.Id descending
                                  select w.Name + " / " + f.Name).FirstOrDefaultAsync(token).ConfigureAwait(false);
                case ProcessBindingEntityKind.Macro:
                    return await (from f in dbContext.CaseWorkflowMacro
                                  join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                                  from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                      .DefaultIfEmpty()
                                  where f.Guid == guid && (f.Deleted == 0 || f.Deleted == null)
                                        && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                  orderby f.Id descending
                                  select w.Name + " / " + f.Name).FirstOrDefaultAsync(token).ConfigureAwait(false);
                case ProcessBindingEntityKind.Model:
                    return await (from m in dbContext.EntityAnalysisModel
                                  where m.Guid == guid && (m.Deleted == 0 || m.Deleted == null)
                                        && m.TenantRegistryId == tenantRegistryId
                                  orderby m.Id descending
                                  select m.Name).FirstOrDefaultAsync(token).ConfigureAwait(false);
                case ProcessBindingEntityKind.Action:
                    return await (from f in dbContext.CaseWorkflowAction
                                  join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                                  from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                      .DefaultIfEmpty()
                                  where f.Guid == guid && (f.Deleted == 0 || f.Deleted == null)
                                        && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                  orderby f.Id descending
                                  select w.Name + " / " + f.Name).FirstOrDefaultAsync(token).ConfigureAwait(false);
                case ProcessBindingEntityKind.Workflow:
                    return await (from w in dbContext.CaseWorkflow
                                  from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                      .DefaultIfEmpty()
                                  where w.Guid == guid && (w.Deleted == 0 || w.Deleted == null)
                                        && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                  orderby w.Id descending
                                  select w.Name).FirstOrDefaultAsync(token).ConfigureAwait(false);
                default:
                    return await (from f in dbContext.CaseWorkflowStatus
                                  join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                                  from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                      .DefaultIfEmpty()
                                  where f.Guid == guid && (f.Deleted == 0 || f.Deleted == null)
                                        && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                  orderby f.Id descending
                                  select w.Name + " / " + f.Name).FirstOrDefaultAsync(token).ConfigureAwait(false);
            }
        }

        private static void RequireKind(int entityKind)
        {
            if (!ProcessBindingCatalogue.IsDeclared((ProcessBindingEntityKind)entityKind))
            {
                throw new ValidationException("EntityKind must be 1 (form), 2 (macro), 3 (status), 4 (case workflow), 5 (action) or 6 (model).");
            }
        }

        private static void RequireDecision(int entityKind, int decision)
        {
            if (!ProcessBindingCatalogue.Allows((ProcessBindingEntityKind)entityKind, decision))
            {
                throw new ValidationException(
                    $"Decision {decision} is not available for this kind of entity. A workflow takes 1, 3, 4 or 5; " +
                    "a status 0 or 2; a form 0 or 6; a macro 0 or 7.");
            }
        }

        private Task<Dictionary<string, string>> NamesAsync(IReadOnlyCollection<string> keys, CancellationToken token)
        {
            return new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName).NamesByKeysAsync(keys, token);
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
                Decision = row.DecisionKindId,
                CompletionPolicy = row.CompletionPolicyId,
                ExpireAfterHours = row.ExpireAfterHours,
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
                if (!permissionValidation.ActiveUser || !permissionValidation.Validate(required))
                {
                    throw new ForbiddenException("The permission needed for this is not held.", required);
                }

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
            catch (ValidationException)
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
    }
}
