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

using System.Collections.Concurrent;
using Jube.BackgroundJobs;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Process.Models;
using Jube.Service.Repository.ProcessInstance;
using log4net;

namespace Jube.Service.Process
{
    public sealed class ProcessOutboxDrainer(
        DbContext dbContext,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        ILog log,
        ProcessChangeAnnouncer? announcer = null,
        ActivationRuleProcessLimits? activationRuleLimits = null)
    {
        public const int MaximumAttempts = 8;
        public static readonly TimeSpan Lease = TimeSpan.FromMinutes(2);
        public static readonly TimeSpan DeferralDelay = TimeSpan.FromSeconds(30);
        public static readonly TimeSpan MaximumBackOff = TimeSpan.FromMinutes(15);

        public static readonly TimeSpan DeferralWarnInterval = TimeSpan.FromMinutes(5);

        private static readonly ConcurrentDictionary<string, DateTime> deferralWarned = new();

        private readonly ActivationRuleProcessLimits ruleLimits =
            activationRuleLimits ?? new ActivationRuleProcessLimits();

        private readonly ProcessOutboxRepository outbox = new(dbContext);

        public static TimeSpan BackOff(int attempts)
        {
            var seconds = 5d * Math.Pow(2, Math.Max(attempts, 1));

            return TimeSpan.FromSeconds(Math.Min(seconds, MaximumBackOff.TotalSeconds));
        }

        public async Task<ProcessDrainResult> DrainOnceAsync(int batchSize, CancellationToken token = default)
        {
            var rows = await outbox.ClaimBatchAsync(batchSize, Lease, token).ConfigureAwait(false);
            int done = 0, deferred = 0, retried = 0, dead = 0;

            foreach (var row in rows)
            {
                token.ThrowIfCancellationRequested();

                if (row.LockedUntilDate <= DateTime.UtcNow)
                {
                    continue;
                }

                try
                {
                    var (matched, fired, wasDeferred) = await ProcessRowAsync(row, token).ConfigureAwait(false);

                    if (wasDeferred)
                    {
                        await outbox.RetryAsync(row.Id, row.LockedUntilDate, row.Attempts,
                            DateTime.UtcNow.Add(DeferralDelay), "CapacityLimit", token).ConfigureAwait(false);
                        deferred++;
                        ProcessMetrics.Event("deferred");
                        WarnDeferral(row, "CapacityLimit", null,
                            "the process capacity limit has been reached, so the event is deferred and retried");
                    }
                    else
                    {
                        await outbox.CompleteAsync(row.Id, row.LockedUntilDate, matched, fired, token)
                            .ConfigureAwait(false);
                        done++;
                        ProcessMetrics.Event("done");
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex) when (ex is ProcessEngineUnavailableException
                                               or ProcessEngineAuthenticationException)
                {
                    await outbox.RetryAsync(row.Id, row.LockedUntilDate, row.Attempts,
                        DateTime.UtcNow.Add(DeferralDelay),
                        ex is ProcessEngineUnavailableException ? "EngineUnavailable" : "EngineCredentialsRefused",
                        token).ConfigureAwait(false);
                    retried++;
                    ProcessMetrics.Event("retried");
                    WarnDeferral(row,
                        ex is ProcessEngineUnavailableException ? "EngineUnavailable" : "EngineCredentialsRefused", ex,
                        "the process engine could not be used, so the event is retried without spending an attempt");
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    var attempts = row.Attempts + 1;
                    var reason = ReasonCode(ex);

                    log.Warn($"ProcessOutbox: event {row.Id} failed with {reason} (attempt {attempts}).", ex);

                    if (attempts >= MaximumAttempts)
                    {
                        await outbox.KillAsync(row.Id, row.LockedUntilDate, attempts, reason, token)
                            .ConfigureAwait(false);
                        dead++;
                        ProcessMetrics.Event("dead");
                    }
                    else
                    {
                        await outbox.RetryAsync(row.Id, row.LockedUntilDate, attempts,
                            DateTime.UtcNow.Add(BackOff(attempts)), reason, token).ConfigureAwait(false);
                        retried++;
                        ProcessMetrics.Event("retried");
                    }
                }
            }

            return new ProcessDrainResult(rows.Count, done, deferred, retried, dead);
        }

        private void WarnDeferral(ProcessOutbox row, string reason, Exception? exception, string message)
        {
            var definitionKey = "";

            try
            {
                if (ProcessEventVariables.Deserialise(row.VariablesJson)
                    .TryGetValue("processDefinitionKey", out var key))
                {
                    definitionKey = key?.ToString() ?? "";
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"ProcessOutbox: the variables of event {row.Id} could not be read for its definition key.",
                    ex);
            }

            var now = DateTime.UtcNow;
            var due = false;

            deferralWarned.AddOrUpdate($"{row.TenantRegistryId}|{reason}|{definitionKey}", _ =>
            {
                due = true;

                return now;
            }, (_, last) =>
            {
                if (now - last < DeferralWarnInterval)
                {
                    return last;
                }

                due = true;

                return now;
            });

            if (!due)
            {
                return;
            }

            var text =
                $"ProcessOutbox: event {row.Id} of tenant {row.TenantRegistryId} (definition '{definitionKey}', reason {reason}): {message}. Further deferrals for this tenant, definition and reason are logged at most every {DeferralWarnInterval.TotalMinutes:0} minutes.";

            if (exception is null)
            {
                log.Warn(text);
            }
            else
            {
                log.Warn(text, exception);
            }
        }

        public static string ReasonCode(Exception exception)
        {
            return exception switch
            {
                NotFoundException => "DefinitionMissing",
                ConflictException => "NotApproved",
                ForbiddenException => "NotPermitted",
                ProcessEngineException => "EngineRefused",
                _ => "Unexpected"
            };
        }

        private async Task<(int Matched, int Fired, bool Deferred)> ProcessRowAsync(
            ProcessOutbox row, CancellationToken token)
        {
            var hooks = await new ProcessHookRepository(dbContext, row.TenantRegistryId, "process-outbox")
                .GetByEventKindIdScopeIdOrderByIdEnabledOnlyAsync(row.EventKindId, row.ScopeId, token)
                .ConfigureAwait(false);

            var kind = (ProcessEventKind)row.EventKindId;
            var available = ProcessEventVariables.Deserialise(row.VariablesJson);
            var instances = new ProcessInstanceRepository(dbContext, row.TenantRegistryId);
            var starter = new ProcessStarter(dbContext, row.TenantRegistryId, engine, tenantMapper, announcer);
            var engineTenant = tenantMapper.ToEngineTenantId(row.TenantRegistryId);
            int matched = 0, fired = 0;
            var deferred = false;

            foreach (var hook in hooks)
            {
                if (hook.BindingId is not null &&
                    !await BindingMatchesAsync(hook, available, token).ConfigureAwait(false))
                {
                    continue;
                }

                matched++;

                if (row.OriginProcessInstanceId is not null && !hook.ReEntrant)
                {
                    continue;
                }

                var variables = ProcessEventVariables.Map(hook.VariableMappingJson, kind, available);

                HookOutcome outcome;

                if (hook.ModeId == (short)ProcessHookMode.Correlate)
                {
                    var delivered = await engine.CorrelateMessageAsync(engineTenant, hook.MessageName ?? string.Empty,
                            row.BusinessKey, ProcessEventVariables.ToProcessVariables(variables), token)
                        .ConfigureAwait(false);

                    outcome = delivered ? HookOutcome.Fired : HookOutcome.Skipped;

                    if (delivered)
                    {
                        JobWakeSignal.Signal(JobWakeNames.ProcessWorker);
                        announcer?.AnnounceProcess(row.TenantRegistryId,
                            ProcessChangeAnnouncer.CaseOf(row.BusinessKey));
                    }
                }
                else
                {
                    outcome = await StartAsync(hook, row, variables, instances, starter, engineTenant, token)
                        .ConfigureAwait(false);
                }

                switch (outcome)
                {
                    case HookOutcome.Fired:
                        fired++;
                        break;
                    case HookOutcome.Deferred:
                        deferred = true;
                        break;
                    case HookOutcome.Skipped:
                    default:
                        break;
                }
            }

            if (kind != ProcessEventKind.ActivationRuleMatched
                || !available.TryGetValue("processDefinitionKey", out var keyValue)
                || keyValue?.ToString() is not { Length: > 0 } definitionKey)
            {
                return (matched, fired, deferred);
            }

            matched++;

            var ruleGuid = available.GetValueOrDefault("activationRuleGuid");
            var ruleDedupKey = $"rule:{ruleGuid}:ev:{row.Id}";

            if (await instances.GetByDedupKeyAsync(ruleDedupKey, token).ConfigureAwait(false) is null
                && await RuleCapacityReachedAsync(definitionKey, instances, engineTenant, token)
                    .ConfigureAwait(false))
            {
                deferred = true;
            }
            else
            {
                await starter.StartAsync(new StartProcessCommand(definitionKey, row.BusinessKey, ruleDedupKey,
                        ProcessEventVariables.Map(null, kind, available), null, null,
                        HookId: null, OutboxId: row.Id, StartedVia: ProcessInstanceService.ActivationRuleStartedVia),
                    token).ConfigureAwait(false);

                fired++;
            }

            return (matched, fired, deferred);
        }

        private async Task<bool> RuleCapacityReachedAsync(
            string definitionKey, ProcessInstanceRepository instances, string engineTenant, CancellationToken token)
        {
            var recent = await instances.CountStartedViaSinceAsync(definitionKey,
                    ProcessInstanceService.ActivationRuleStartedVia, DateTime.UtcNow.AddMinutes(-1), token)
                .ConfigureAwait(false);

            if (recent >= ruleLimits.MaxStartsPerMinute)
            {
                return true;
            }

            var running = await engine.CountUnfinishedInstancesAsync(engineTenant, definitionKey, token)
                .ConfigureAwait(false);

            return running >= ruleLimits.MaxConcurrentInstances;
        }

        private async Task<bool> BindingMatchesAsync(
            ProcessHook hook, Dictionary<string, object?> available, CancellationToken token)
        {
            var binding = await new ProcessBindingRepository(dbContext, hook.TenantRegistryId, "process-outbox")
                .GetByIdAsync(hook.BindingId!.Value, token).ConfigureAwait(false);

            if (binding is null || !binding.Enabled)
            {
                return false;
            }

            var variable = ProcessBindingCatalogue.EventVariable((ProcessBindingEntityKind)binding.EntityKindId);

            return available.TryGetValue(variable, out var value)
                   && string.Equals(value?.ToString(), binding.EntityGuid.ToString(),
                       StringComparison.OrdinalIgnoreCase);
        }

        private async Task<HookOutcome> StartAsync(
            ProcessHook hook, ProcessOutbox row, IReadOnlyDictionary<string, object?> variables,
            ProcessInstanceRepository instances, ProcessStarter starter, string engineTenant, CancellationToken token)
        {
            var dedupKey = hook is { DedupePerBusinessKey: true, BindingId: null }
                ? $"hook:{hook.Id}:bk:{row.BusinessKey}"
                : $"hook:{hook.Id}:ev:{row.Id}";

            if (await instances.GetByDedupKeyAsync(dedupKey, token).ConfigureAwait(false) is null)
            {
                var recent = await instances.CountStartedSinceAsync(hook.Id, DateTime.UtcNow.AddMinutes(-1), token)
                    .ConfigureAwait(false);

                if (recent >= hook.MaxStartsPerMinute)
                {
                    return HookOutcome.Deferred;
                }

                var running = await engine.CountUnfinishedInstancesAsync(engineTenant, hook.DefinitionKey, token)
                    .ConfigureAwait(false);

                if (running >= hook.MaxConcurrentInstances)
                {
                    return HookOutcome.Deferred;
                }
            }

            await starter.StartAsync(new StartProcessCommand(hook.DefinitionKey, row.BusinessKey, dedupKey, variables,
                null, null, hook.Id, row.Id), token).ConfigureAwait(false);

            return HookOutcome.Fired;
        }
    }
}