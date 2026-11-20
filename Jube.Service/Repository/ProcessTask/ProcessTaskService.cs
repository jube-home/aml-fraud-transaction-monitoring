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

using System.Text.RegularExpressions;
using Jube.Data.Context;
using Jube.Process.Abstractions.Exceptions;
using Jube.Data.Process;
using Jube.Service.EntityApproval;
using Jube.Service.Process;
using Jube.Service.Process.Calendar;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseWorkflowFormEntry;
using Jube.Dto.Repository.ProcessTask;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;

namespace Jube.Service.Repository.ProcessTask
{
    public sealed class ProcessTaskService
    {
        public const int CompletePermission = 83;
        public const int AdministerPermission = 84;
        public const int MaximumTasks = 200;
        public const int MaximumReasonCharacters = 1000;
        public const string FormKeyPrefix = "jube-case-form:";

        private static readonly int[] completePermissions = [CompletePermission];
        private static readonly Regex outcomePattern = new("^[a-z][a-z0-9-]{0,31}$", RegexOptions.Compiled);
        private static readonly Regex formKey = new(
            "^jube-case-form:(?<guid>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})$",
            RegexOptions.Compiled);

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly IProcessEngine engine;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly int tenantRegistryId;
        private readonly IProcessTenantMapper tenantMapper;
        private readonly string userName;

        private ProcessTaskService(
            DbContext dbContext, string userName, int tenantRegistryId, PermissionValidation permissionValidation,
            ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus, IProcessEngine engine,
            IProcessTenantMapper tenantMapper)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.engine = engine;
            this.tenantMapper = tenantMapper;
        }

        public static IReadOnlyList<int> RequiredPermissions => completePermissions;

        public static Task<ProcessTaskService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IServiceChangeBus serviceChangeBus,
            IProcessEngine engine, IProcessTenantMapper tenantMapper, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, serviceChangeBus, engine, tenantMapper,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessTaskService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IServiceChangeBus serviceChangeBus,
            IProcessEngine engine, IProcessTenantMapper tenantMapper, ILog auditLog,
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

            return new ProcessTaskService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log, auditLog, serviceChangeBus, engine, tenantMapper);
        }

        public Task<List<ProcessTaskDto>> ListAsync(CancellationToken token = default)
        {
            return RunAsync("List", completePermissions, async op =>
            {
                var visible = await VisibleAsync(token).ConfigureAwait(false);

                op.Rows(visible.Count);

                return visible.Select(v => v.Dto)
                    .OrderBy(d => d.DueDate is null)
                    .ThenBy(d => d.DueDate)
                    .ThenBy(d => d.Created)
                    .ToList();
            });
        }

        public Task<ProcessTaskDiagramDto> GetDiagramAsync(string taskId, CancellationToken token = default)
        {
            return RunAsync("GetDiagram", completePermissions, async _ =>
            {
                var found = (await VisibleAsync(token).ConfigureAwait(false)).FirstOrDefault(v => v.Task.Id == taskId)
                            ?? throw new NotFoundException("There is no such task for you to see.");

                var row = await new ProcessInstanceRepository(dbContext, tenantRegistryId)
                    .GetByIdAsync(found.Dto.InstanceId, token).ConfigureAwait(false);

                var version = row is null
                    ? null
                    : await new ProcessDefinitionVersionRepository(dbContext, userName)
                        .GetByIdAsync(row.DefinitionVersionId, token).ConfigureAwait(false);

                if (version is null)
                {
                    throw new NotFoundException("There is no such task for you to see.");
                }

                return new ProcessTaskDiagramDto
                {
                    DiagramXml = version.Content,
                    VersionNumber = version.VersionNumber,
                    ActivityId = found.Task.TaskDefinitionKey
                };
            });
        }

        public Task<ProcessTaskDto> ClaimAsync(
            string taskId, Func<int, string?, Task>? setCaseLock, CancellationToken token = default)
        {
            return RunAsync("Claim", completePermissions, async op =>
            {
                var found = (await VisibleAsync(token).ConfigureAwait(false))
                    .FirstOrDefault(v => v.Task.Id == taskId)
                            ?? throw new NotFoundException("There is no such task for you to claim.");

                await ClaimCoreAsync(found, setCaseLock, token).ConfigureAwait(false);

                op.Entity(found.Dto.CaseId ?? 0);
                op.Updated();

                found.Dto.Assignee = userName;
                found.Dto.ClaimedByMe = true;

                return found.Dto;
            });
        }

        public Task<ProcessTaskDto> ReleaseAsync(
            string taskId, Func<int, string?, Task>? setCaseLock, CancellationToken token = default)
        {
            return RunAsync("Release", completePermissions, async op =>
            {
                var found = (await VisibleAsync(token).ConfigureAwait(false))
                    .FirstOrDefault(v => v.Task.Id == taskId)
                            ?? throw new NotFoundException("There is no such task for you to release.");

                var holder = found.Task.Assignee;

                if (holder is null)
                {
                    return found.Dto;
                }

                var mine = string.Equals(holder, userName, StringComparison.Ordinal);

                if (!mine && !permissionValidation.HoldsAll([AdministerPermission]))
                {
                    throw new ForbiddenException("Only the person who claimed a task, or an administrator of process incidents, can release it.", [AdministerPermission]);
                }

                await engine.UnclaimTaskAsync(taskId, token).ConfigureAwait(false);
                await new ProcessTaskClaimRepository(dbContext, tenantRegistryId).ClearAsync(taskId, token)
                    .ConfigureAwait(false);

                if (setCaseLock is not null && found.Dto.CaseId is { } caseId)
                {
                    try
                    {
                        await setCaseLock(caseId, null).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!mine && ex is not OperationCanceledException)
                    {
                        log.Warn($"ProcessTask: task {taskId} was released by an administrator but the case lock " +
                                 $"of the previous holder was left for a supervisor to break ({ex.GetType().Name}).");
                    }
                }

                op.Entity(found.Dto.CaseId ?? 0);
                op.Updated();

                found.Dto.Assignee = null;
                found.Dto.ClaimedByMe = false;

                return found.Dto;
            });
        }

        public Task<ProcessTaskDto> ReassignAsync(
            string taskId, string? toUser, string? reason, Func<int, string?, Task>? setCaseLock = null,
            CancellationToken token = default)
        {
            return RunAsync("Reassign", [AdministerPermission], async op =>
            {
                var target = toUser?.Trim() ?? string.Empty;
                var why = reason?.Trim() ?? string.Empty;

                if (target.Length is 0 or > 200 || why.Length is 0 or > MaximumReasonCharacters)
                {
                    throw new ValidationException(
                        $"A person to hand the task to and a reason of up to {MaximumReasonCharacters} characters are needed.");
                }

                var targetTenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, target, token)
                    .ConfigureAwait(false);

                if (targetTenant != tenantRegistryId)
                {
                    throw new ValidationException("There is no such person in this tenant.");
                }

                var targetPermissions = await PermissionValidation.CreateAsync(dbContext, target, log, token)
                    .ConfigureAwait(false);

                if (!targetPermissions.ActiveUser || !targetPermissions.HoldsAll([CompletePermission]))
                {
                    throw new ValidationException("That person cannot complete process tasks.");
                }

                var role = await (from u in dbContext.UserRegistry
                                  join r in dbContext.RoleRegistry on u.RoleRegistryGuid equals r.Guid
                                  where u.Name == target && (r.Deleted == 0 || r.Deleted == null)
                                  select r.Name).FirstOrDefaultAsync(token).ConfigureAwait(false);

                var task = role is null
                    ? null
                    : (await engine.ListTasksAsync(tenantMapper.ToEngineTenantId(tenantRegistryId), [role], null,
                        MaximumTasks, token).ConfigureAwait(false)).FirstOrDefault(t => t.Id == taskId);

                if (task is null)
                {
                    throw new NotFoundException("That task is not offered to the person's role.");
                }

                var instances = new ProcessInstanceRepository(dbContext, tenantRegistryId);
                var row = await instances.GetByEngineInstanceIdAsync(task.ProcessInstanceId, token)
                              .ConfigureAwait(false)
                          ?? throw new NotFoundException("That task is not offered to the person's role.");

                var version = await new ProcessDefinitionVersionRepository(dbContext, userName)
                    .GetByIdAsync(row.DefinitionVersionId, token).ConfigureAwait(false);

                if (version is null
                    || !targetPermissions.HoldsAll(ProcessDefinitionMapper.ToIntList(version.RequiredPermissionsJson)))
                {
                    throw new ValidationException("That person does not hold the permissions the process needs.");
                }

                var policy = ProcessTaskPolicies.Of($"version:{version.Id}", version.Content)
                    .GetValueOrDefault(task.TaskDefinitionKey);

                if (policy is { DifferentPerson: true } && await ExcludedAsync(row, task, target, token)
                        .ConfigureAwait(false))
                {
                    throw new ConflictException("The process requires a different person for this step, and that person has already taken part.");
                }

                if (task.Assignee is not null)
                {
                    await engine.UnclaimTaskAsync(taskId, token).ConfigureAwait(false);
                }

                int? caseId = int.TryParse(row.BusinessKey, out var parsed) ? parsed : null;

                if (setCaseLock is not null && caseId is not null)
                {
                    try
                    {
                        await setCaseLock(caseId.Value, target).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        log.Warn($"ProcessTask: task {taskId} was reassigned but the case lock stayed as it was " +
                                 $"({ex.GetType().Name}).");
                    }
                }

                await engine.ClaimTaskAsync(taskId, target, token).ConfigureAwait(false);
                await new ProcessTaskClaimRepository(dbContext, tenantRegistryId).RecordAsync(taskId, target, token)
                    .ConfigureAwait(false);

                log.Info($"ProcessTask.Reassign: task {taskId} handed to {target} by {userName}: {why}");

                op.Entity(int.TryParse(row.BusinessKey, out var reassignedCase) ? reassignedCase : 0);
                op.Updated();

                return new ProcessTaskDto
                {
                    TaskId = task.Id,
                    Name = task.Name,
                    Created = task.Created,
                    InstanceId = row.Id,
                    DefinitionKey = row.DefinitionKey,
                    DefinitionName = (await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                        .NamesByKeysAsync([row.DefinitionKey], token).ConfigureAwait(false))
                        .GetValueOrDefault(row.DefinitionKey),
                    BusinessKey = row.BusinessKey,
                    Assignee = target,
                    CaseId = caseId,
                    Description = policy?.Documentation
                };
            });
        }

        private async Task ClaimCoreAsync(Visible found, Func<int, string?, Task>? setCaseLock, CancellationToken token)
        {
            if (found.Task.Assignee is not null)
            {
                if (string.Equals(found.Task.Assignee, userName, StringComparison.Ordinal))
                {
                    return;
                }

                throw new ConflictException($"The task has been claimed by {found.Task.Assignee}.");
            }

            var lockedCase = false;

            if (setCaseLock is not null && found.Dto.CaseId is { } caseId)
            {
                await setCaseLock(caseId, userName).ConfigureAwait(false);
                lockedCase = true;
            }

            try
            {
                await engine.ClaimTaskAsync(found.Task.Id, userName, token).ConfigureAwait(false);
                await new ProcessTaskClaimRepository(dbContext, tenantRegistryId)
                    .RecordAsync(found.Task.Id, userName, token).ConfigureAwait(false);
            }
            catch (Exception claimFailure)
            {
                if (lockedCase && setCaseLock is not null)
                {
                    try
                    {
                        await setCaseLock(found.Dto.CaseId!.Value, null).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        log.Warn($"ProcessTask: the case lock taken for task {found.Task.Id} could not be undone " +
                                 $"after the claim failed ({ex.GetType().Name}).");
                    }
                }

                if (claimFailure is ProcessEngineConflictException)
                {
                    throw new ConflictException("The task has just been claimed by someone else.");
                }

                throw;
            }

            found.Task = found.Task with { Assignee = userName };
        }

        public Task<ProcessTaskCompleteResultDto> CompleteAsync(
            string taskId, CaseWorkflowFormEntryDto? entry,
            Func<CaseWorkflowFormEntryDto, Task<CaseWorkflowFormEntryDto>> submit,
            Func<int, string?, Task>? setCaseLock = null, CancellationToken token = default,
            string? outcome = null, string? reason = null)
        {
            return RunAsync("Complete", completePermissions, async op =>
            {
                var word = outcome?.Trim();
                var why = reason?.Trim();

                if (word is { Length: > 0 } && !outcomePattern.IsMatch(word))
                {
                    throw new ValidationException(
                        "The outcome must be a short lower-case word of up to 32 letters, digits or hyphens.");
                }

                if (why is { Length: > MaximumReasonCharacters })
                {
                    throw new ValidationException($"The reason must be up to {MaximumReasonCharacters} characters.");
                }

                var repository = new ProcessTaskCompletionRepository(dbContext, tenantRegistryId);
                var already = await repository.GetAsync(taskId, token).ConfigureAwait(false);

                if (already?.AcknowledgedDate is not null)
                {
                    return new ProcessTaskCompleteResultDto
                    {
                        AlreadyCompleted = true,
                        FormEntryId = already.FormEntryId
                    };
                }

                var found = (await VisibleAsync(token).ConfigureAwait(false))
                    .FirstOrDefault(v => v.Task.Id == taskId)
                            ?? throw new NotFoundException("There is no such task for you to complete.");

                if (found.Task.Assignee is not null
                    && !string.Equals(found.Task.Assignee, userName, StringComparison.Ordinal))
                {
                    throw new ConflictException($"The task has been claimed by {found.Task.Assignee}.");
                }

                if (found.Dto.Outcomes.Count > 0)
                {
                    var choices = string.Join(", ", found.Dto.Outcomes.Select(o => o.Key));

                    if (string.IsNullOrEmpty(word))
                    {
                        throw new ValidationException($"This step needs an outcome chosen from: {choices}.");
                    }

                    var chosen = found.Dto.Outcomes.FirstOrDefault(o => string.Equals(o.Key, word, StringComparison.Ordinal))
                                 ?? throw new ValidationException(
                                     $"The outcome '{word}' is not one this step offers. Choose one of: {choices}.");

                    if (chosen.NeedsReason && string.IsNullOrEmpty(why))
                    {
                        throw new ValidationException($"The outcome '{chosen.Label}' needs a reason.");
                    }
                }

                var completion = already;

                if (completion is null)
                {
                    completion = await repository.TryBeginAsync(new ProcessTaskCompletion
                    {
                        EngineTaskId = taskId,
                        ProcessInstanceId = found.Task.ProcessInstanceId,
                        TaskDefinitionKey = found.Task.TaskDefinitionKey,
                        CompletedUser = userName
                    }, token).ConfigureAwait(false)
                                 ?? await repository.GetAsync(taskId, token).ConfigureAwait(false)
                                 ?? throw new ConflictException("The task is being completed by someone else.");
                }

                try
                {
                    await ClaimCoreAsync(found, setCaseLock, token).ConfigureAwait(false);
                }
                catch
                {
                    await repository.DeleteUnsubmittedAsync(completion.Id, CancellationToken.None)
                        .ConfigureAwait(false);

                    throw;
                }

                var variables = new Dictionary<string, ProcessVariable>(StringComparer.Ordinal)
                {
                    [$"{Sanitise(found.Task.TaskDefinitionKey)}_completedBy"] = ProcessVariable.Text(userName)
                };

                if (!string.IsNullOrEmpty(word))
                {
                    variables[$"{Sanitise(found.Task.TaskDefinitionKey)}_outcome"] = ProcessVariable.Text(word);
                }

                if (!string.IsNullOrEmpty(why))
                {
                    variables[$"{Sanitise(found.Task.TaskDefinitionKey)}_reason"] = ProcessVariable.Text(why);
                }

                var entryId = completion.FormEntryId;

                if (found.Dto.CaseWorkflowFormId is not null && entryId is null)
                {
                    if (entry is null)
                    {
                        await repository.DeleteUnsubmittedAsync(completion.Id, token).ConfigureAwait(false);

                        throw new ValidationException("This task needs its case form submitted to complete it.");
                    }

                    if (entry.CaseId != found.Dto.CaseId || entry.CaseWorkflowFormId != found.Dto.CaseWorkflowFormId)
                    {
                        await repository.DeleteUnsubmittedAsync(completion.Id, token).ConfigureAwait(false);

                        throw new ValidationException("The submission is not for this task's case and form.");
                    }

                    try
                    {
                        using var origin = ProcessEventOrigin.Begin(found.Task.ProcessInstanceId);

                        entryId = (await submit(entry).ConfigureAwait(false)).Id;
                    }
                    catch
                    {
                        await repository.DeleteUnsubmittedAsync(completion.Id, CancellationToken.None)
                            .ConfigureAwait(false);

                        throw;
                    }

                    await repository.SetEntryAsync(completion.Id, entryId.Value, token).ConfigureAwait(false);
                }

                if (entry is not null && found.FormVariables.Count > 0)
                {
                    foreach (var (name, value) in ProcessFormVariables.Collect(found.FormVariables, entry.Payload, log))
                    {
                        variables.TryAdd(name, value);
                    }
                }

                if (entryId is not null)
                {
                    variables[$"{Sanitise(found.Task.TaskDefinitionKey)}_formEntryId"] =
                        ProcessVariable.Integer(entryId.Value);
                }

                await engine.CompleteTaskAsync(taskId, variables, token).ConfigureAwait(false);
                await repository.AcknowledgeAsync(completion.Id, token).ConfigureAwait(false);
                await new ProcessTaskClaimRepository(dbContext, tenantRegistryId).ClearAsync(taskId, token)
                    .ConfigureAwait(false);

                if (setCaseLock is not null && found.Dto.CaseId is { } lockedCaseId)
                {
                    try
                    {
                        await setCaseLock(lockedCaseId, null).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        log.Warn($"ProcessTask: the case lock taken to complete task {taskId} could not be given back " +
                                 $"({ex.GetType().Name}).");
                    }
                }

                op.Entity((int)Math.Min(completion.Id, int.MaxValue));
                op.Updated();

                return new ProcessTaskCompleteResultDto { AlreadyCompleted = false, FormEntryId = entryId };
            });
        }

        private static string Sanitise(string value)
        {
            return Regex.Replace(value, "[^A-Za-z0-9_]", "_");
        }

        private async Task<List<Visible>> VisibleAsync(CancellationToken token)
        {
            var role = await RoleNameAsync(token).ConfigureAwait(false);

            if (role is null)
            {
                return [];
            }

            var tasks = await engine.ListTasksAsync(tenantMapper.ToEngineTenantId(tenantRegistryId), [role], null,
                MaximumTasks, token).ConfigureAwait(false);

            var visible = new List<Visible>();
            var dueCalculator = ProcessDueCalculator.For(dbContext, tenantRegistryId, token);
            var instances = new ProcessInstanceRepository(dbContext, tenantRegistryId);
            var versions = new ProcessDefinitionVersionRepository(dbContext, userName);

            foreach (var task in tasks)
            {
                var row = await instances.GetByEngineInstanceIdAsync(task.ProcessInstanceId, token)
                    .ConfigureAwait(false);

                var version = row is null
                    ? null
                    : await versions.GetByIdAsync(row.DefinitionVersionId, token).ConfigureAwait(false);

                if (row is null || version is null
                                || !permissionValidation.HoldsAll(
                                    ProcessDefinitionMapper.ToIntList(version.RequiredPermissionsJson)))
                {
                    continue;
                }

                var policy = ProcessTaskPolicies.Of($"version:{version.Id}", version.Content)
                    .GetValueOrDefault(task.TaskDefinitionKey);

                if (policy is { DifferentPerson: true } && await ExcludedAsync(row, task, userName, token)
                        .ConfigureAwait(false))
                {
                    continue;
                }

                var dto = new ProcessTaskDto
                {
                    TaskId = task.Id,
                    Name = task.Name,
                    Created = task.Created,
                    InstanceId = row.Id,
                    DefinitionKey = row.DefinitionKey,
                    BusinessKey = row.BusinessKey,
                    Assignee = task.Assignee,
                    ClaimedByMe = string.Equals(task.Assignee, userName, StringComparison.Ordinal)
                };

                dto.Description = policy?.Documentation;

                if (policy is { Outcomes.Count: > 0 })
                {
                    dto.OffersOutcome = true;
                    dto.Outcomes = [.. policy.Outcomes.Select(o => new ProcessTaskOutcomeDto
                    {
                        Key = o.Key,
                        Label = o.Label,
                        NeedsReason = o.NeedsReason
                    })];
                }

                if (await dueCalculator.DueAsync(policy, task.Created?.UtcDateTime).ConfigureAwait(false) is { } dueUtc)
                {
                    dto.DueDate = new DateTimeOffset(dueUtc, TimeSpan.Zero);
                    dto.Overdue = dto.DueDate < DateTimeOffset.UtcNow;
                }

                var request = await dbContext.CaseDecisionRequest
                    .Where(w => w.TenantRegistryId == tenantRegistryId && w.ProcessInstanceId == row.Id
                                && w.StateId == (short)CaseDecisionState.Pending)
                    .Select(r => new { r.Id, r.KindId, r.CaseId })
                    .FirstOrDefaultAsync(token).ConfigureAwait(false);

                if (row.BusinessKey.StartsWith(ApprovalProcessService.BusinessKeyPrefix, StringComparison.Ordinal))
                {
                    dto.OffersOutcome = true;
                    dto.Subject = await ApprovalSubjectAsync(row.BusinessKey, token).ConfigureAwait(false);
                }

                if (request is not null)
                {
                    dto.OffersOutcome = true;
                    dto.DecisionRequestId = request.Id;
                    dto.DecisionKind = request.KindId;
                    dto.CaseId = request.CaseId;
                }

                var match = task.FormKey is null ? null : formKey.Match(task.FormKey);

                if (match is { Success: true } && int.TryParse(row.BusinessKey, out var caseId))
                {
                    await FillFormAsync(dto, Guid.Parse(match.Groups["guid"].Value), caseId, token)
                        .ConfigureAwait(false);
                }

                if (dto.CaseKeyValue is null
                    && (dto.CaseId ?? (int.TryParse(row.BusinessKey, out var businessCaseId) ? businessCaseId : null))
                    is { } caseToName)
                {
                    await FillCaseAsync(dto, caseToName, token).ConfigureAwait(false);
                }

                visible.Add(new Visible(task, dto, policy?.FormVariables ?? []));
            }

            var names = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                .NamesByKeysAsync(visible.Select(v => v.Dto.DefinitionKey).ToList(), token).ConfigureAwait(false);

            foreach (var item in visible)
            {
                item.Dto.DefinitionName = names.GetValueOrDefault(item.Dto.DefinitionKey);
            }

            return visible;
        }

        private async Task<string?> ApprovalSubjectAsync(string businessKey, CancellationToken token)
        {
            var parts = businessKey[ApprovalProcessService.BusinessKeyPrefix.Length..].Split(':');

            if (parts.Length != 3 || !int.TryParse(parts[0], out var kind) || !int.TryParse(parts[1], out var entity)
                || !Enum.IsDefined(typeof(Jube.Data.Repository.Models.EntityApprovalKind), kind))
            {
                return null;
            }

            var subject = await new Jube.Data.Query.GetEntityApprovalSubjectByEntityIdQuery
                    .GetEntityApprovalSubjectByEntityIdQuery(dbContext, tenantRegistryId)
                .ExecuteAsync((Jube.Data.Repository.Models.EntityApprovalKind)kind, entity, token)
                .ConfigureAwait(false);

            return subject is null ? null : $"{(Jube.Data.Repository.Models.EntityApprovalKind)kind}: {subject.Name} version {parts[2]}";
        }

        private async Task<bool> ExcludedAsync(
            Jube.Data.Poco.ProcessInstance row, Jube.Process.Abstractions.Models.ProcessTask task, string user, CancellationToken token)
        {
            if (string.Equals(row.StartedUser, user, StringComparison.Ordinal))
            {
                return true;
            }

            return await dbContext.ProcessTaskCompletion
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0
                            && w.ProcessInstanceId == task.ProcessInstanceId && w.CompletedUser == user
                            && (w.TaskDefinitionKey == null || w.TaskDefinitionKey != task.TaskDefinitionKey))
                .AnyAsync(token).ConfigureAwait(false);
        }

        private async Task FillCaseAsync(ProcessTaskDto dto, int caseId, CancellationToken token)
        {
            var caseRow = await (from c in dbContext.Case
                                 join w in dbContext.CaseWorkflow on c.CaseWorkflowGuid equals w.Guid
                                 from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId).DefaultIfEmpty()
                                 where c.Id == caseId && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                                      && (w.Deleted == 0 || w.Deleted == null)
                                 select new { c.CaseKey, c.CaseKeyValue })
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (caseRow is null)
            {
                return;
            }

            dto.CaseId = caseId;
            dto.CaseKey = caseRow.CaseKey;
            dto.CaseKeyValue = caseRow.CaseKeyValue;
        }

        private async Task FillFormAsync(ProcessTaskDto dto, Guid formGuid, int caseId, CancellationToken token)
        {
            var form = await (from f in dbContext.CaseWorkflowForm
                              join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                              from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId).DefaultIfEmpty()
                              where f.Guid == formGuid && (f.Deleted == 0 || f.Deleted == null)
                                                       && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                              orderby f.Id descending
                              select new { f.Id, f.Name })
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

            var caseRow = await (from c in dbContext.Case
                                 join w in dbContext.CaseWorkflow on c.CaseWorkflowGuid equals w.Guid
                                 from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId).DefaultIfEmpty()
                                 where c.Id == caseId && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                                      && (w.Deleted == 0 || w.Deleted == null)
                                 select new { c.CaseKey, c.CaseKeyValue })
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (form is null || caseRow is null)
            {
                return;
            }

            dto.CaseId = caseId;
            dto.CaseKey = caseRow.CaseKey;
            dto.CaseKeyValue = caseRow.CaseKeyValue;
            dto.CaseWorkflowFormId = form.Id;
            dto.FormName = form.Name;
        }

        private async Task<string?> RoleNameAsync(CancellationToken token)
        {
            var roleGuid = await dbContext.UserRegistry
                .Where(w => w.Name == userName && (w.Deleted == 0 || w.Deleted == null))
                .Select(s => s.RoleRegistryGuid).FirstOrDefaultAsync(token).ConfigureAwait(false);

            return await dbContext.RoleRegistry
                .Where(w => w.Guid == roleGuid && w.TenantRegistryId == tenantRegistryId
                                               && (w.Deleted == 0 || w.Deleted == null))
                .Select(s => s.Name).FirstOrDefaultAsync(token).ConfigureAwait(false);
        }

        private async Task<T> RunAsync<T>(string operation, int[] required, Func<OperationScope, Task<T>> action)
        {
            using var op = OperationScope.Start("ProcessTask", operation, userName, tenantRegistryId, auditLog, log,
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
                log.Error($"ProcessTask.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private sealed class Visible(
            Jube.Process.Abstractions.Models.ProcessTask task, ProcessTaskDto dto,
            IReadOnlyList<FormVariableMapping> formVariables)
        {
            public IReadOnlyList<FormVariableMapping> FormVariables { get; } = formVariables;
            public Jube.Process.Abstractions.Models.ProcessTask Task { get; set; } = task;
            public ProcessTaskDto Dto { get; } = dto;
        }
    }
}
