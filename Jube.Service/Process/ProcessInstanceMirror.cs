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
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Calendar;
using Jube.Service.Process.Models;
using log4net;
using Jube.Data.Query.GetProcessInstancesWithFailedStepQuery;

namespace Jube.Service.Process
{
    public sealed class ProcessInstanceMirror(
        DbContext dbContext,
        IProcessEngine engine,
        int tenantRegistryId,
        ILog log,
        ProcessChangeAnnouncer? announcer = null)
    {
        public const int MaximumInstancesPerSweep = 1000;
        public const int MaximumEngineCallsPerSweep = 200;
        public const int MaximumOutcomeCharacters = 200;
        public const string OutcomeVariable = "outcome";
        public const short WaitingOnRole = 1;
        public const short WaitingOnPerson = 2;
        public const short WaitingOnTimer = 3;
        public const short WaitingOnMessage = 4;
        public const short WaitingOnNothing = 5;

        public async Task<int> MirrorAsync(
            IReadOnlyDictionary<string, ProcessTask> open, IReadOnlyDictionary<string, string> groups,
            CancellationToken token = default)
        {
            var instances = new ProcessInstanceRepository(dbContext, tenantRegistryId);
            var versions = new ProcessDefinitionVersionRepository(dbContext, "process-notifier");
            var rows = await instances.ListRunningForMirrorAsync(MaximumInstancesPerSweep, token).ConfigureAwait(false);

            if (rows.Count == 0)
            {
                return 0;
            }

            var tasksByInstance = open.Values.GroupBy(t => t.ProcessInstanceId, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.OrderBy(t => t.Created).First(), StringComparer.Ordinal);

            var failed = await new GetProcessInstancesWithFailedStepQuery(dbContext, tenantRegistryId).ExecuteAsync(
                [.. rows.Select(r => r.EngineInstanceId)], token).ConfigureAwait(false);

            var policies = new Dictionary<int, IReadOnlyDictionary<string, TaskPolicy>>();
            var dueCalculator = ProcessDueCalculator.For(dbContext, tenantRegistryId, token);
            var untouched = new List<long>();
            var now = DateTime.UtcNow;
            var calls = 0;
            var mirrored = 0;

            foreach (var row in rows)
            {
                token.ThrowIfCancellationRequested();

                var hasIncident = failed.Contains(row.EngineInstanceId);
                ProcessInstanceMirrorValues? values;

                if (tasksByInstance.TryGetValue(row.EngineInstanceId, out var task))
                {
                    if (!policies.TryGetValue(row.DefinitionVersionId, out var policy))
                    {
                        var version = await versions.GetByIdAsync(row.DefinitionVersionId, token).ConfigureAwait(false);

                        policy = version is null
                            ? new Dictionary<string, TaskPolicy>()
                            : ProcessTaskPolicies.Of($"version:{version.Id}", version.Content);

                        policies[row.DefinitionVersionId] = policy;
                    }

                    var due = await dueCalculator.DueAsync(policy.GetValueOrDefault(task.TaskDefinitionKey),
                        task.Created?.UtcDateTime).ConfigureAwait(false);

                    values = FromTask(task, groups.GetValueOrDefault(task.Id), due, hasIncident, now);
                }
                else if (calls < MaximumEngineCallsPerSweep)
                {
                    calls++;

                    try
                    {
                        var history = await engine.GetActivityHistoryAsync(row.EngineInstanceId, token)
                            .ConfigureAwait(false);

                        if (history.Count > 0 && history.All(a => a.EndTime is not null))
                        {
                            await EndAsync(instances, row.Id, row.EngineInstanceId, history, token)
                                .ConfigureAwait(false);

                            mirrored++;
                            announcer?.AnnounceProcess(tenantRegistryId,
                                ProcessChangeAnnouncer.CaseOf(row.BusinessKey));

                            continue;
                        }

                        values = FromActivity(history, hasIncident, now);
                    }
                    catch (ProcessEngineException ex)
                    {
                        log.Warn(
                            $"ProcessInstanceMirror: instance {row.Id} could not be read from the engine ({ex.GetType().Name}).");

                        continue;
                    }
                }
                else
                {
                    continue;
                }

                if (Same(row, values))
                {
                    untouched.Add(row.Id);

                    continue;
                }

                var moved = row.CurrentStepKey != values.CurrentStepKey || row.WaitingOnKindId != values.WaitingOnKindId
                                                                        || row.WaitingOnName != values.WaitingOnName;

                values.LastChangeDate = moved
                    ? values.WaitingSince ?? now
                    : row.LastChangeDate ?? row.CreatedDate;

                await instances.ApplyMirrorAsync(row.Id, values, token).ConfigureAwait(false);
                mirrored++;
                announcer?.AnnounceProcess(tenantRegistryId, ProcessChangeAnnouncer.CaseOf(row.BusinessKey));
            }

            if (untouched.Count > 0)
            {
                await instances.TouchMirroredAsync(untouched, now, token).ConfigureAwait(false);
            }

            return mirrored;
        }

        private async Task EndAsync(
            ProcessInstanceRepository instances, long id, string engineInstanceId,
            IReadOnlyList<ActivityHistoryItem> history, CancellationToken token)
        {
            string? outcome = null;

            try
            {
                var variables = await engine.GetVariablesAsync(engineInstanceId, 200, token).ConfigureAwait(false);

                if (variables.TryGetValue(OutcomeVariable, out var found) && !string.IsNullOrWhiteSpace(found.Raw))
                {
                    outcome = found.Raw.Length > MaximumOutcomeCharacters
                        ? found.Raw[..MaximumOutcomeCharacters]
                        : found.Raw;
                }
            }
            catch (ProcessEngineException ex)
            {
                log.Warn(
                    $"ProcessInstanceMirror: the outcome of instance {id} could not be read ({ex.GetType().Name}).");
            }

            outcome ??= history
                .Where(a => !a.Cancelled && a.ActivityType.EndsWith("EndEvent", StringComparison.OrdinalIgnoreCase)
                                         && !string.IsNullOrWhiteSpace(a.ActivityName))
                .OrderBy(a => a.EndTime).Select(a => a.ActivityName).LastOrDefault();

            if (outcome is { Length: > MaximumOutcomeCharacters })
            {
                outcome = outcome[..MaximumOutcomeCharacters];
            }

            var ended = history.Max(a => a.EndTime)!.Value.UtcDateTime;
            var last = history.OrderBy(a => a.EndTime).Last();
            var state = last.Cancelled
                ? ProcessCompletionPolicy.Terminated
                : ProcessCompletionPolicy.Completed;

            await instances.MarkEndedByEngineAsync(id, state, outcome!, ended, token).ConfigureAwait(false);
        }

        private static ProcessInstanceMirrorValues FromTask(
            ProcessTask task, string? group, DateTime? due, bool hasIncident, DateTime now)
        {
            var created = task.Created?.UtcDateTime;

            var claimed = !string.IsNullOrWhiteSpace(task.Assignee);

            return new ProcessInstanceMirrorValues
            {
                CurrentStepKey = Truncate(task.TaskDefinitionKey, 100),
                CurrentStepName = Truncate(string.IsNullOrWhiteSpace(task.Name) ? task.TaskDefinitionKey : task.Name,
                    200),
                WaitingOnKindId = claimed ? WaitingOnPerson : WaitingOnRole,
                WaitingOnName = Truncate(claimed ? task.Assignee : group, 200),
                WaitingSince = created,
                DueDate = due,
                Overdue = due < now,
                HasIncident = hasIncident,
                MirroredDate = now
            };
        }

        private static ProcessInstanceMirrorValues FromActivity(
            IReadOnlyList<ActivityHistoryItem> history, bool hasIncident, DateTime now)
        {
            var current = history.Where(a => a.EndTime is null).OrderBy(a => a.StartTime).LastOrDefault();

            if (current is null)
            {
                return new ProcessInstanceMirrorValues
                {
                    WaitingOnKindId = WaitingOnNothing,
                    HasIncident = hasIncident,
                    MirroredDate = now
                };
            }

            var type = current.ActivityType.ToLowerInvariant();
            var kind = type switch
            {
                _ when type.Contains("timer", StringComparison.Ordinal) => WaitingOnTimer,
                _ when type.Contains("message", StringComparison.Ordinal)
                       || type.Contains("receivetask", StringComparison.Ordinal)
                       || type.Contains("signal", StringComparison.Ordinal)
                       || type.Contains("eventbased", StringComparison.Ordinal) => WaitingOnMessage,
                "usertask" when !string.IsNullOrWhiteSpace(current.Assignee) => WaitingOnPerson,
                "usertask" => WaitingOnRole,
                _ => WaitingOnNothing
            };

            return new ProcessInstanceMirrorValues
            {
                CurrentStepKey = Truncate(current.ActivityId, 100),
                CurrentStepName = Truncate(string.IsNullOrWhiteSpace(current.ActivityName)
                    ? current.ActivityId
                    : current.ActivityName, 200),
                WaitingOnKindId = kind,
                WaitingOnName = kind == WaitingOnPerson ? Truncate(current.Assignee, 200) : null,
                WaitingSince = current.StartTime?.UtcDateTime,
                HasIncident = hasIncident,
                MirroredDate = now
            };
        }

        private static bool Same(Data.Poco.ProcessInstance row, ProcessInstanceMirrorValues values)
        {
            return row.CurrentStepKey == values.CurrentStepKey && row.CurrentStepName == values.CurrentStepName
                                                               && row.WaitingOnKindId == values.WaitingOnKindId
                                                               && row.WaitingOnName == values.WaitingOnName
                                                               && row.WaitingSince == values.WaitingSince
                                                               && row.DueDate == values.DueDate
                                                               && row.Overdue == values.Overdue
                                                               && row.HasIncident == values.HasIncident;
        }

        private static string? Truncate(string? value, int length)
        {
            return value is null || value.Length <= length ? value : value[..length];
        }
    }
}