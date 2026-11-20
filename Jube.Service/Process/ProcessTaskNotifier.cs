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
using Jube.Data.Process;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Calendar;
using Jube.Service.Process.Models;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Repository.ProcessTask;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Newtonsoft.Json;

namespace Jube.Service.Process
{
    public sealed class ProcessTaskNotifier(
        DbContext dbContext, IProcessEngine engine, IProcessTenantMapper tenantMapper, ILog log,
        TimeSpan? idleRelease = null, Func<string, int, Task>? releaseCaseLock = null,
        ProcessTaskEmailOptions? email = null, ProcessChangeAnnouncer? announcer = null)
    {
        public const string DedupePrefix = "ptask:";
        public const string OverduePrefix = "ptaskdue:";

        private const int DirectAssigneeChunk = 50;

        public async Task<ProcessNotifySweepResult> SweepOnceAsync(CancellationToken token = default)
        {
            var tenants = await dbContext.ProcessDefinition.Where(w => w.Deleted == 0).Select(s => s.TenantRegistryId).Distinct()
                .ToListAsync(token).ConfigureAwait(false);

            int notified = 0, resolved = 0, failed = 0;

            foreach (var tenant in tenants)
            {
                token.ThrowIfCancellationRequested();

                try
                {
                    var (n, r) = await SweepTenantAsync(tenant, token).ConfigureAwait(false);

                    notified += n;
                    resolved += r;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    failed++;
                    log.Warn($"ProcessTaskNotifier: tenant {tenant} could not be swept ({ex.GetType().Name}).");
                }
            }

            return new ProcessNotifySweepResult(tenants.Count, notified, resolved, failed);
        }

        private async Task NoticeOverdueAsync(
            int tenant, ProcessTask task, Jube.Data.Poco.ProcessInstance row,
            Jube.Data.Poco.ProcessDefinitionVersion version, int? caseId, IReadOnlyCollection<string> recipients,
            UserNotificationRepository notifications, IReadOnlyDictionary<string, string> names,
            ProcessDueCalculator dueCalculator, ProcessTaskEmailer? emailer,
            ProcessTaskPolicies.TaskPolicy? policy, CancellationToken token)
        {
            var dueAt = await dueCalculator.DueAsync(policy, task.Created?.UtcDateTime).ConfigureAwait(false);

            if (dueAt is not { } dueUtc || dueUtc > DateTime.UtcNow)
            {
                return;
            }

            var dueText = new DateTimeOffset(dueUtc, TimeSpan.Zero).ToString("o");

            var prefix = $"{OverduePrefix}{task.Id}:";

            var first = !await dbContext.UserNotification
                .AnyAsync(w => w.TenantRegistryId == tenant && w.DedupeKey.StartsWith(prefix), token)
                .ConfigureAwait(false);

            foreach (var user in recipients.Where(u => !string.IsNullOrWhiteSpace(u)))
            {
                await notifications.InsertIfNewAsync(new UserNotification
                {
                    Guid = Guid.NewGuid(),
                    TenantRegistryId = tenant,
                    RecipientUser = user,
                    KindId = (short)NotificationKind.ProcessTaskOverdue,
                    PriorityId = (short)NotificationPriority.High,
                    CaseId = null,
                    ArgumentsJson = JsonConvert.SerializeObject(new
                    {
                        task = task.Name,
                        step = task.Name,
                        process = names.GetValueOrDefault(row.DefinitionKey) ?? row.DefinitionKey,
                        taskId = task.Id,
                        caseId,
                        dueDate = dueText
                    }),
                    DedupeKey = prefix + user,
                    CreatedDate = DateTime.UtcNow
                }, token).ConfigureAwait(false);
            }

            if (emailer is not null)
            {
                await emailer.SendAsync(ProcessTaskEmailKind.Overdue, task.Id, task.Name,
                    names.GetValueOrDefault(row.DefinitionKey) ?? row.DefinitionKey, policy?.Documentation, caseId,
                    dueUtc, recipients, token).ConfigureAwait(false);
            }

            if (first && caseId is { } id)
            {
                await ProcessEventEmitter.EmitCaseActivityAsync(dbContext, id, ProcessEventKind.ProcessTaskOverdue,
                    new Dictionary<string, object>
                    {
                        ["taskName"] = task.Name,
                        ["taskKey"] = task.TaskDefinitionKey,
                        ["dueDate"] = dueText,
                        ["processKey"] = row.DefinitionKey,
                        ["processName"] = names.GetValueOrDefault(row.DefinitionKey) ?? row.DefinitionKey
                    }, "process-notifier", token).ConfigureAwait(false);
            }
        }

        private async Task ReleaseIdleAsync(
            int tenant, IReadOnlyDictionary<string, ProcessTask> open, ProcessInstanceRepository instances,
            CancellationToken token)
        {
            var claims = new ProcessTaskClaimRepository(dbContext, tenant);

            foreach (var claim in await claims.ListHeldBeforeAsync(DateTime.UtcNow.AddMinutes(1), 500, token)
                         .ConfigureAwait(false))
            {
                if (!open.TryGetValue(claim.EngineTaskId, out var task))
                {
                    await claims.ClearAsync(claim.EngineTaskId, token).ConfigureAwait(false);

                    continue;
                }

                if (idleRelease is null || claim.ClaimedDate > DateTime.UtcNow - idleRelease.Value)
                {
                    continue;
                }

                await engine.UnclaimTaskAsync(task.Id, token).ConfigureAwait(false);
                await claims.ClearAsync(task.Id, token).ConfigureAwait(false);

                var row = await instances.GetByEngineInstanceIdAsync(task.ProcessInstanceId, token)
                    .ConfigureAwait(false);

                if (releaseCaseLock is not null && row is not null && int.TryParse(row.BusinessKey, out var caseId))
                {
                    try
                    {
                        await releaseCaseLock(claim.ClaimedUser, caseId).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        log.Warn($"ProcessTaskNotifier: task {task.Id} was released after being held too long, but " +
                                 $"the case lock of {claim.ClaimedUser} was left for a supervisor ({ex.GetType().Name}).");
                    }
                }

                announcer?.AnnounceProcess(tenant, ProcessChangeAnnouncer.CaseOf(row?.BusinessKey));

                log.Info($"ProcessTaskNotifier: task {task.Id} held by {claim.ClaimedUser} since " +
                         $"{claim.ClaimedDate:o} was released after the idle limit.");
            }
        }

        private async Task<ProcessTaskEmailer?> CreateEmailerAsync(int tenant, CancellationToken token)
        {
            if (email is null)
            {
                return null;
            }

            var settings = await dbContext.TenantRegistry.Where(w => w.Id == tenant)
                .Select(s => new { s.ProcessTaskEmailModeId, s.ProcessTaskEmailLanguageId })
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

            return ProcessTaskEmailSettings.IsEnabled(settings?.ProcessTaskEmailModeId, email.Enabled)
                ? new ProcessTaskEmailer(dbContext, tenant, email, log,
                    ProcessTaskEmailSettings.Culture(settings?.ProcessTaskEmailLanguageId, email.DefaultLanguage))
                : null;
        }

        private async Task NoticeTaskAsync(
            int tenant, ProcessTask task, Jube.Data.Poco.ProcessInstance row,
            Jube.Data.Poco.ProcessDefinitionVersion version, int? caseId, IReadOnlyCollection<string> recipients,
            UserNotificationRepository notifications, IReadOnlyDictionary<string, string> processNames,
            ProcessDueCalculator dueCalculator, ProcessTaskEmailer? emailer, CancellationToken token)
        {
            var policy = ProcessTaskPolicies.Of($"version:{version.Id}", version.Content)
                .GetValueOrDefault(task.TaskDefinitionKey);

            await NoticeOverdueAsync(tenant, task, row, version, caseId, recipients, notifications,
                processNames, dueCalculator, emailer, policy, token).ConfigureAwait(false);

            if (emailer is not null && task.Created is { } taskCreated
                                    && taskCreated.UtcDateTime > DateTime.UtcNow.AddHours(-ProcessTaskEmailer.MaximumCreatedAgeHours))
            {
                await emailer.SendAsync(ProcessTaskEmailKind.Created, task.Id, task.Name,
                    processNames.GetValueOrDefault(row.DefinitionKey) ?? row.DefinitionKey,
                    policy?.Documentation, caseId,
                    await dueCalculator.DueAsync(policy, taskCreated.UtcDateTime).ConfigureAwait(false),
                    recipients, token).ConfigureAwait(false);
            }
        }

        private async Task<(int Notified, int Resolved)> SweepTenantAsync(int tenant, CancellationToken token)
        {
            var roles = await (from role in dbContext.RoleRegistry
                               join grant in dbContext.RoleRegistryPermission on role.Id equals grant.RoleRegistryId
                               where role.TenantRegistryId == tenant && (role.Deleted == 0 || role.Deleted == null)
                                     && role.Active == 1 && grant.PermissionSpecificationId == ProcessTaskService.CompletePermission
                                     && (grant.Deleted == 0 || grant.Deleted == null) && grant.Active == 1
                               select new { role.Id, role.Guid, role.Name })
                .Distinct().ToListAsync(token).ConfigureAwait(false);

            var notifications = new UserNotificationRepository(dbContext);
            var instances = new ProcessInstanceRepository(dbContext, tenant);
            var versions = new ProcessDefinitionVersionRepository(dbContext, "process-notifier");
            var engineTenant = tenantMapper.ToEngineTenantId(tenant);
            var open = new Dictionary<string, ProcessTask>(StringComparer.Ordinal);
            var groups = new Dictionary<string, string>(StringComparer.Ordinal);
            var notified = 0;
            var grantedByUser = new Dictionary<string, HashSet<int?>>(StringComparer.Ordinal);
            var dueCalculator = ProcessDueCalculator.For(dbContext, tenant, token);

            var emailer = await CreateEmailerAsync(tenant, token).ConfigureAwait(false);

            var names = await dbContext.ProcessDefinition
                .Where(w => w.TenantRegistryId == tenant && w.Deleted == 0 && w.KindId == (byte)ProcessDefinitionKind.Bpmn)
                .Select(s => new { s.DefinitionKey, s.Name }).ToListAsync(token).ConfigureAwait(false);

            var processNames = names.ToDictionary(n => n.DefinitionKey, n => n.Name, StringComparer.Ordinal);

            foreach (var role in roles)
            {
                if (string.IsNullOrWhiteSpace(role.Name))
                {
                    continue;
                }

                var granted = (await dbContext.RoleRegistryPermission
                    .Where(w => w.RoleRegistryId == role.Id && (w.Deleted == 0 || w.Deleted == null) && w.Active == 1)
                    .Select(s => s.PermissionSpecificationId).ToListAsync(token).ConfigureAwait(false))
                    .ToHashSet();

                var users = await dbContext.UserRegistry
                    .Where(w => w.RoleRegistryGuid == role.Guid && (w.Deleted == 0 || w.Deleted == null) && w.Active == 1)
                    .Select(s => s.Name).ToListAsync(token).ConfigureAwait(false);

                foreach (var user in users.Where(u => !string.IsNullOrWhiteSpace(u)))
                {
                    grantedByUser[user] = granted;
                }

                var tasks = await engine.ListTasksAsync(engineTenant, [role.Name], null,
                    ProcessTaskService.MaximumTasks, token).ConfigureAwait(false);

                foreach (var task in tasks)
                {
                    open[task.Id] = task;
                    groups[task.Id] = role.Name;

                    var row = await instances.GetByEngineInstanceIdAsync(task.ProcessInstanceId, token)
                        .ConfigureAwait(false);

                    var version = row is null
                        ? null
                        : await versions.GetByIdAsync(row.DefinitionVersionId, token).ConfigureAwait(false);

                    if (row is null || version is null
                                    || !ProcessDefinitionMapper.ToIntList(version.RequiredPermissionsJson)
                                        .All(p => granted.Contains(p)))
                    {
                        continue;
                    }

                    int? caseId = int.TryParse(row.BusinessKey, out var parsed) ? parsed : null;

                    IReadOnlyCollection<string> recipients = task.Assignee is null ? users : [task.Assignee];

                    await NoticeTaskAsync(tenant, task, row, version, caseId, recipients, notifications, processNames,
                        dueCalculator, emailer, token).ConfigureAwait(false);

                    if (task.Assignee is not null)
                    {
                        continue;
                    }

                    foreach (var user in users.Where(u => !string.IsNullOrWhiteSpace(u)))
                    {
                        var created = await notifications.InsertIfNewAsync(new UserNotification
                        {
                            Guid = Guid.NewGuid(),
                            TenantRegistryId = tenant,
                            RecipientUser = user,
                            KindId = (short)NotificationKind.ProcessTaskWaiting,
                            PriorityId = (short)NotificationPriority.Normal,
                            CaseId = null,
                            ArgumentsJson = JsonConvert.SerializeObject(new
                            {
                                task = task.Name,
                                step = task.Name,
                                process = processNames.GetValueOrDefault(row.DefinitionKey) ?? row.DefinitionKey,
                                taskId = task.Id,
                                caseId
                            }),
                            DedupeKey = DedupePrefix + task.Id,
                            CreatedDate = DateTime.UtcNow
                        }, token).ConfigureAwait(false);

                        if (created)
                        {
                            notified++;
                        }
                    }
                }
            }

            foreach (var chunk in grantedByUser.Keys.Order(StringComparer.Ordinal).Chunk(DirectAssigneeChunk))
            {
                var assigned = await engine.ListAssignedTasksAsync(engineTenant, chunk,
                    ProcessTaskService.MaximumTasks, token).ConfigureAwait(false);

                foreach (var task in assigned)
                {
                    if (open.ContainsKey(task.Id) || task.Assignee is null
                                                  || !grantedByUser.TryGetValue(task.Assignee, out var held))
                    {
                        continue;
                    }

                    open[task.Id] = task;

                    var row = await instances.GetByEngineInstanceIdAsync(task.ProcessInstanceId, token)
                        .ConfigureAwait(false);

                    var version = row is null
                        ? null
                        : await versions.GetByIdAsync(row.DefinitionVersionId, token).ConfigureAwait(false);

                    if (row is null || version is null
                                    || !ProcessDefinitionMapper.ToIntList(version.RequiredPermissionsJson)
                                        .All(p => held.Contains(p)))
                    {
                        continue;
                    }

                    int? caseId = int.TryParse(row.BusinessKey, out var parsed) ? parsed : null;

                    await NoticeTaskAsync(tenant, task, row, version, caseId, [task.Assignee], notifications,
                        processNames, dueCalculator, emailer, token).ConfigureAwait(false);
                }
            }

            var active = await notifications.ListActiveByDedupePrefixAsync(tenant, DedupePrefix, token)
                .ConfigureAwait(false);

            var stale = active.Where(n =>
                {
                    var taskId = n.DedupeKey[DedupePrefix.Length..];

                    return !open.TryGetValue(taskId, out var task)
                           || (task.Assignee is not null
                               && !string.Equals(task.Assignee, n.RecipientUser, StringComparison.Ordinal));
                })
                .Select(n => n.Id).ToList();

            var overdue = await notifications.ListActiveByDedupePrefixAsync(tenant, OverduePrefix, token)
                .ConfigureAwait(false);

            stale.AddRange(overdue
                .Where(n => !open.ContainsKey(n.DedupeKey[OverduePrefix.Length..].Split(':')[0]))
                .Select(n => n.Id));

            var resolved = stale.Count == 0
                ? 0
                : await notifications.ResolveAsync(stale, token).ConfigureAwait(false);

            if (notified > 0 || resolved > 0)
            {
                announcer?.Announce(tenant, null, ProcessChangeAnnouncer.TaskArea, ProcessChangeAnnouncer.SearchArea);
            }

            await ReleaseIdleAsync(tenant, open, instances, token).ConfigureAwait(false);

            try
            {
                await new ProcessInstanceMirror(dbContext, engine, tenant, log, announcer).MirrorAsync(open, groups, token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"ProcessTaskNotifier: tenant {tenant} could not have its instances mirrored ({ex.GetType().Name}).");
            }

            return (notified, resolved);
        }
    }
}
