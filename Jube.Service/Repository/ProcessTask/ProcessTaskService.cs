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

using Jube.Process.Abstractions;
using Jube.Service.Agent.Models;
using System.ComponentModel;
using System.Text.RegularExpressions;
using FluentValidation.Results;
using Jube.BackgroundJobs;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Data.Query.GetProcessCaseByIdQuery;
using Jube.Data.Query.GetProcessCaseWorkflowFormByGuidQuery;
using Jube.Data.Query.GetRoleNameByUserNameQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseWorkflowFormEntry;
using Jube.Dto.Repository.ProcessTask;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Resources;
using Jube.Service.EntityApproval;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Process;
using Jube.Service.Process.Calendar;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Repository.ProcessTask.Models;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ProcessTask
{
    public sealed partial class ProcessTaskService
    {
        public const int CompletePermission = 83;
        public const int AdministerPermission = 84;
        public const int MaximumTasks = 200;
        public const int MaximumReasonCharacters = 1000;
        public const string FormKeyPrefix = "jube-case-form:";

        private static readonly int[] completePermissions = [CompletePermission];
        private static readonly int[] administerPermissions = [AdministerPermission];

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly IProcessEngine engine;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly IProcessTenantMapper tenantMapper;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessTaskService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IProcessEngine engine, IProcessTenantMapper tenantMapper, IStringLocalizer strings)
        {
            this.strings = strings;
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

        public static IReadOnlyList<int> AdministerPermissions => administerPermissions;

        public static Task<ProcessTaskService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, IProcessEngine engine,
            IProcessTenantMapper tenantMapper,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, engine, tenantMapper,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessTaskService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, IProcessEngine engine,
            IProcessTenantMapper tenantMapper, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessTaskResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessTask.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessTaskResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessTask.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessTaskResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessTaskService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log, auditLog,
                serviceChangeBus, engine, tenantMapper, strings);
        }

        [Description("Lists the process tasks open to the caller (assigned to them or to a role they hold), " +
                     "each with the case it is about and when it was created.")]
        [ServiceOperation("ProcessTaskList", OperationKind.Read, Idempotent = true)]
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

        [Description("Returns the BPMN diagram of the version of the process a task belongs to, and the " +
                     "activity that is waiting for it.")]
        [ServiceOperation("ProcessTaskGetDiagram", OperationKind.Read, Idempotent = true)]
        public Task<ProcessTaskDiagramDto> GetDiagramAsync(
            [Description("Engine identifier of the task, from ProcessTaskList.")]
            string taskId,
            CancellationToken token = default)
        {
            return RunAsync("GetDiagram", completePermissions, async _ =>
            {
                var found = (await VisibleAsync(token).ConfigureAwait(false)).FirstOrDefault(v => v.Task.Id == taskId)
                            ?? throw new NotFoundException(strings[ProcessTaskResources.TaskNotFoundToSee]);

                var row = await new ProcessInstanceRepository(dbContext, tenantRegistryId)
                    .GetByIdAsync(found.Dto.InstanceId, token).ConfigureAwait(false);

                var version = row is null
                    ? null
                    : await new ProcessDefinitionVersionRepository(dbContext, userName)
                        .GetByIdAsync(row.DefinitionVersionId, token).ConfigureAwait(false);

                if (version is null)
                {
                    throw new NotFoundException(strings[ProcessTaskResources.TaskNotFoundToSee]);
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
                            ?? throw new NotFoundException(strings[ProcessTaskResources.TaskNotFoundToClaim]);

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
                            ?? throw new NotFoundException(strings[ProcessTaskResources.TaskNotFoundToRelease]);

                var holder = found.Task.Assignee;

                if (holder is null)
                {
                    return found.Dto;
                }

                var mine = string.Equals(holder, userName, StringComparison.Ordinal);

                if (!mine && !permissionValidation.HoldsAll([AdministerPermission]))
                {
                    throw new ForbiddenException(strings[ProcessTaskResources.ReleaseNotAllowed],
                        [AdministerPermission]);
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
            return RunAsync("Reassign", administerPermissions, async op =>
            {
                var target = toUser?.Trim() ?? string.Empty;
                var why = reason?.Trim() ?? string.Empty;

                if (target.Length is 0 or > 200 || why.Length is 0 or > MaximumReasonCharacters)
                {
                    throw Invalid("UserName", ProcessTaskResources.HandOverRequired, "HandOverRequired",
                        MaximumReasonCharacters);
                }

                var targetTenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, target, token)
                    .ConfigureAwait(false);

                if (targetTenant != tenantRegistryId)
                {
                    throw Invalid("UserName", ProcessTaskResources.PersonNotFound, "PersonNotFound");
                }

                var targetPermissions = await PermissionValidation.CreateAsync(dbContext, target, log, token)
                    .ConfigureAwait(false);

                if (!targetPermissions.ActiveUser || !targetPermissions.HoldsAll([CompletePermission]))
                {
                    throw Invalid("UserName", ProcessTaskResources.PersonCannotComplete, "PersonCannotComplete");
                }

                var role = await new GetRoleNameByUserNameQuery(dbContext).ExecuteAsync(target, null, token)
                    .ConfigureAwait(false);

                var task = role is null
                    ? null
                    : (await engine.ListTasksAsync(tenantMapper.ToEngineTenantId(tenantRegistryId), [role], null,
                        MaximumTasks, token).ConfigureAwait(false)).FirstOrDefault(t => t.Id == taskId);

                if (task is null)
                {
                    throw new NotFoundException(strings[ProcessTaskResources.TaskNotOfferedToRole]);
                }

                var instances = new ProcessInstanceRepository(dbContext, tenantRegistryId);
                var row = await instances.GetByEngineInstanceIdAsync(task.ProcessInstanceId, token)
                              .ConfigureAwait(false)
                          ?? throw new NotFoundException(strings[ProcessTaskResources.TaskNotOfferedToRole]);

                var version = await new ProcessDefinitionVersionRepository(dbContext, userName)
                    .GetByIdAsync(row.DefinitionVersionId, token).ConfigureAwait(false);

                if (version is null
                    || !targetPermissions.HoldsAll(ProcessDefinitionMapper.ToIntList(version.RequiredPermissionsJson)))
                {
                    throw Invalid("UserName", ProcessTaskResources.PersonLacksPermissions, "PersonLacksPermissions");
                }

                var policy = ProcessTaskPolicies.Of($"version:{version.Id}", version.Content)
                    .GetValueOrDefault(task.TaskDefinitionKey);

                if (policy is { DifferentPerson: true } && await ExcludedAsync(row, task, target, token)
                        .ConfigureAwait(false))
                {
                    throw new ConflictException(strings[ProcessTaskResources.DifferentPersonRequired]);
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
                            .GetNamesByDefinitionKeysAsync([row.DefinitionKey], token).ConfigureAwait(false))
                        .GetValueOrDefault(row.DefinitionKey),
                    BusinessKey = row.BusinessKey,
                    Assignee = target,
                    CaseId = caseId,
                    Description = policy?.Documentation
                };
            });
        }

        private async Task ClaimCoreAsync(VisibleProcessTask found, Func<int, string?, Task>? setCaseLock,
            CancellationToken token)
        {
            if (found.Task.Assignee is not null)
            {
                if (string.Equals(found.Task.Assignee, userName, StringComparison.Ordinal))
                {
                    return;
                }

                throw new ConflictException(string.Format(strings[ProcessTaskResources.TaskClaimedBy],
                    found.Task.Assignee));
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
                // codeql[cs/constant-condition]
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
                    throw new ConflictException(strings[ProcessTaskResources.TaskJustClaimed]);
                }

                throw;
            }

            found.Task = found.Task with { Assignee = userName };
        }

        public Task<ProcessTaskCompleteResultDto> CompleteAsync(string taskId, CaseWorkflowFormEntryDto? entry,
            Func<CaseWorkflowFormEntryDto, Task<CaseWorkflowFormEntryDto>> submit,
            Func<int, string?, Task>? setCaseLock = null,
            string? outcome = null, string? reason = null, CancellationToken token = default)
        {
            return RunAsync("Complete", completePermissions, async op =>
            {
                var word = outcome?.Trim();
                var why = reason?.Trim();

                if (word is { Length: > 0 } && !OutcomePattern().IsMatch(word))
                {
                    throw Invalid("Outcome", ProcessTaskResources.OutcomeInvalid, "OutcomeInvalid");
                }

                if (why is { Length: > MaximumReasonCharacters })
                {
                    throw Invalid("Reason", ProcessTaskResources.ReasonMaxLength, "ReasonMaximumLength",
                        MaximumReasonCharacters);
                }

                var repository = new ProcessTaskCompletionRepository(dbContext, tenantRegistryId);
                var already = await repository.GetByEngineTaskIdAsync(taskId, token).ConfigureAwait(false);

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
                            ?? throw new NotFoundException(strings[ProcessTaskResources.TaskNotFoundToComplete]);

                if (found.Task.Assignee is not null
                    && !string.Equals(found.Task.Assignee, userName, StringComparison.Ordinal))
                {
                    throw new ConflictException(string.Format(strings[ProcessTaskResources.TaskClaimedBy],
                        found.Task.Assignee));
                }

                if (found.Dto.Outcomes.Count > 0)
                {
                    var choices = string.Join(", ", found.Dto.Outcomes.Select(o => o.Key));

                    if (string.IsNullOrEmpty(word))
                    {
                        throw Invalid("Outcome", ProcessTaskResources.OutcomeRequired, "OutcomeNotEmpty", choices);
                    }

                    var chosen =
                        found.Dto.Outcomes.FirstOrDefault(o => string.Equals(o.Key, word, StringComparison.Ordinal))
                        ?? throw Invalid("Outcome", ProcessTaskResources.OutcomeNotOffered, "OutcomeNotOffered", word,
                            choices);

                    if (chosen.NeedsReason && string.IsNullOrEmpty(why))
                    {
                        throw Invalid("Reason", ProcessTaskResources.OutcomeNeedsReason, "ReasonNotEmpty",
                            chosen.Label);
                    }
                }

                // codeql[cs/constant-condition]
                var completion = already ?? await repository.TryBeginAsync(new ProcessTaskCompletion
                    {
                        EngineTaskId = taskId,
                        ProcessInstanceId = found.Task.ProcessInstanceId,
                        TaskDefinitionKey = found.Task.TaskDefinitionKey,
                        CompletedUser = userName
                    }, token).ConfigureAwait(false)
                    ?? await repository.GetByEngineTaskIdAsync(taskId, token).ConfigureAwait(false)
                    ?? throw new ConflictException(strings[ProcessTaskResources.TaskBeingCompleted]);

                try
                {
                    await ClaimCoreAsync(found, setCaseLock, token).ConfigureAwait(false);
                }
                catch
                {
                    await repository.DeleteUnsubmittedAsync(completion.Id, userName, CancellationToken.None)
                        .ConfigureAwait(false);

                    throw;
                }

                if (!string.Equals(completion.CompletedUser, userName, StringComparison.Ordinal))
                {
                    if (await repository.UpdateCompletedUserAsync(completion.Id, completion.CompletedUser, userName,
                            token).ConfigureAwait(false) == 0)
                    {
                        throw new ConflictException(strings[ProcessTaskResources.TaskBeingCompleted]);
                    }

                    completion.CompletedUser = userName;
                }

                var variables = new Dictionary<string, ProcessVariable>(StringComparer.Ordinal)
                {
                    [ProcessVariableNames.Prefix(found.Task.TaskDefinitionKey, "completedBy")] =
                        ProcessVariable.Text(userName)
                };

                if (!string.IsNullOrEmpty(word))
                {
                    variables[ProcessVariableNames.Prefix(found.Task.TaskDefinitionKey, "outcome")] =
                        ProcessVariable.Text(word);
                }

                if (!string.IsNullOrEmpty(why))
                {
                    variables[ProcessVariableNames.Prefix(found.Task.TaskDefinitionKey, "reason")] =
                        ProcessVariable.Text(why);
                }

                var entryId = completion.FormEntryId;

                if (found.Dto.CaseWorkflowFormId is not null && entryId is null)
                {
                    if (entry is null)
                    {
                        await repository.DeleteUnsubmittedAsync(completion.Id, userName, token).ConfigureAwait(false);

                        throw Invalid("CaseForm", ProcessTaskResources.CaseFormRequired, "CaseFormRequired");
                    }

                    if (entry.CaseId != found.Dto.CaseId || entry.CaseWorkflowFormId != found.Dto.CaseWorkflowFormId)
                    {
                        await repository.DeleteUnsubmittedAsync(completion.Id, userName, token).ConfigureAwait(false);

                        throw Invalid("CaseForm", ProcessTaskResources.CaseFormMismatch, "CaseFormMismatch");
                    }

                    try
                    {
                        using var origin = ProcessEventOrigin.Begin(found.Task.ProcessInstanceId);

                        entryId = (await submit(entry).ConfigureAwait(false)).Id;
                    }
                    catch
                    {
                        await repository.DeleteUnsubmittedAsync(completion.Id, userName, CancellationToken.None)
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
                    variables[ProcessVariableNames.Prefix(found.Task.TaskDefinitionKey, "formEntryId")] =
                        ProcessVariable.Integer(entryId.Value);
                }

                await engine.CompleteTaskAsync(taskId, variables, token).ConfigureAwait(false);
                JobWakeSignal.Signal(JobWakeNames.ProcessWorker);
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
                        log.Warn(
                            $"ProcessTask: the case lock taken to complete task {taskId} could not be given back " +
                            $"({ex.GetType().Name}).");
                    }
                }

                op.Entity((int)Math.Min(completion.Id, int.MaxValue));
                op.Updated();
                ProcessChangeAnnouncer.For(serviceChangeBus).AnnounceProcess(tenantRegistryId, found.Dto.CaseId);

                return new ProcessTaskCompleteResultDto { AlreadyCompleted = false, FormEntryId = entryId };
            });
        }

        private async Task<List<VisibleProcessTask>> VisibleAsync(CancellationToken token)
        {
            var role = await RoleNameAsync(token).ConfigureAwait(false);

            if (role is null)
            {
                return [];
            }

            var tasks = await engine.ListTasksAsync(tenantMapper.ToEngineTenantId(tenantRegistryId), [role], null,
                MaximumTasks, token).ConfigureAwait(false);

            var visible = new List<VisibleProcessTask>();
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
                    ClaimedByMe = string.Equals(task.Assignee, userName, StringComparison.Ordinal),
                    Description = policy?.Documentation
                };

                if (policy is { Outcomes.Count: > 0 })
                {
                    dto.OffersOutcome = true;
                    dto.Outcomes =
                    [
                        .. policy.Outcomes.Select(o => new ProcessTaskOutcomeDto
                        {
                            Key = o.Key,
                            Label = o.Label,
                            NeedsReason = o.NeedsReason
                        })
                    ];
                }

                if (await dueCalculator.DueAsync(policy, task.Created?.UtcDateTime).ConfigureAwait(false) is { } dueUtc)
                {
                    dto.DueDate = new DateTimeOffset(dueUtc, TimeSpan.Zero);
                    dto.Overdue = dto.DueDate < DateTimeOffset.UtcNow;
                }

                var request = await new CaseDecisionRequestRepository(dbContext, userName)
                    .GetByProcessInstanceIdStateIdAsync(row.Id, (short)CaseDecisionState.Pending, token)
                    .ConfigureAwait(false);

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

                var match = task.FormKey is null ? null : FormKey().Match(task.FormKey);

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

                visible.Add(new VisibleProcessTask(task, dto, policy?.FormVariables ?? []));
            }

            var names = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                .GetNamesByDefinitionKeysAsync([.. visible.Select(v => v.Dto.DefinitionKey)], token)
                .ConfigureAwait(false);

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

            return subject is null
                ? null
                : $"{(Jube.Data.Repository.Models.EntityApprovalKind)kind}: {subject.Name} version {parts[2]}";
        }

        private async Task<bool> ExcludedAsync(
            Jube.Data.Poco.ProcessInstance row, Jube.Process.Abstractions.Models.ProcessTask task, string user,
            CancellationToken token)
        {
            if (string.Equals(row.StartedUser, user, StringComparison.Ordinal))
            {
                return true;
            }

            return await new ProcessTaskCompletionRepository(dbContext, tenantRegistryId)
                .ExistsByProcessInstanceIdCompletedUserExceptTaskDefinitionKeyAsync(task.ProcessInstanceId, user,
                    task.TaskDefinitionKey, token).ConfigureAwait(false);
        }

        private async Task FillCaseAsync(ProcessTaskDto dto, int caseId, CancellationToken token)
        {
            var caseRow = await new GetProcessCaseByIdQuery(dbContext, tenantRegistryId).ExecuteAsync(caseId, token)
                .ConfigureAwait(false);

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
            var form = await new GetProcessCaseWorkflowFormByGuidQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(formGuid, token).ConfigureAwait(false);

            var caseRow = await new GetProcessCaseByIdQuery(dbContext, tenantRegistryId).ExecuteAsync(caseId, token)
                .ConfigureAwait(false);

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
            var roleGuid = (await new UserRegistryRepository(dbContext, tenantRegistryId)
                .GetByUserNameAsync(userName, token)
                .ConfigureAwait(false))?.RoleRegistryGuid;

            if (roleGuid is null)
            {
                return null;
            }

            return (await new RoleRegistryRepository(dbContext, tenantRegistryId).GetByGuidAsync(roleGuid.Value, token)
                .ConfigureAwait(false))?.Name;
        }

        private async Task<T> RunAsync<T>(string operation, int[] required, Func<OperationScope, Task<T>> action)
        {
            using var op = OperationScope.Start("ProcessTask", operation, userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted($"ProcessTask.{operation}", required);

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
                log.Error($"ProcessTask.{operation}: unexpected failure user={userName}", ex);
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

            throw new ForbiddenException(strings[ProcessTaskResources.PermissionDenied], required);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"ProcessTask: validation failed user={userName} props=[{propertyName}] code={errorCode}");
            }

            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(propertyName, string.Format(strings[resourceKey], arguments))
                {
                    ErrorCode = errorCode
                }
            ]));
        }

        [GeneratedRegex("^[a-z][a-z0-9-]{0,31}$")]
        private static partial Regex OutcomePattern();

        [GeneratedRegex(
            "^jube-case-form:(?<guid>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})$")]
        private static partial Regex FormKey();
    }
}