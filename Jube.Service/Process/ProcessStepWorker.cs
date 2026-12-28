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

using Jube.BackgroundJobs.PlatformHold;
using System.Collections.Concurrent;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Models;
using log4net;
using Newtonsoft.Json;
using Jube.Data.Query.GetApprovedProcessTopicsAllTenantsQuery;

namespace Jube.Service.Process
{
    public sealed class ProcessStepWorker(
        Func<DbContext> contextFactory,
        IExternalTaskSource source,
        IProcessTenantMapper tenantMapper,
        IProcessIdentityResolver identities,
        IReadOnlyCollection<IStepExecutor> executors,
        ProcessWorkerOptions options,
        ILog log,
        ProcessChangeAnnouncer? announcer = null,
        BackgroundJobs.Interfaces.IBackgroundJobRegistry? backgroundJobs = null)
    {
        public const string InitiatorVariable = "jubeInitiator";
        public const string RunAsVariable = "jubeRunAs";
        public const int MaximumMessageCharacters = 500;

        private readonly BackgroundJobs.BackgroundJob lockExtenderJob =
            (backgroundJobs ?? new BackgroundJobs.BackgroundJobRegistry())
            .Register("ProcessWorker:LockExtender", oneShot: true);

        private readonly SemaphoreSlim global = new(Math.Max(options.MaxConcurrency, 1));
        private readonly ConcurrentDictionary<int, SemaphoreSlim> perTenant = new();

        public async Task<int> RunOnceAsync(CancellationToken token = default)
        {
            var topics = await ServedTopicsAsync(token).ConfigureAwait(false);

            if (topics.Count == 0)
            {
                return 0;
            }

            var tasks = await source.FetchAndLockAsync(
                    new ExternalTaskFetchRequest(options.WorkerId, options.BatchSize, options.LongPoll, topics), token)
                .ConfigureAwait(false);

            await Task.WhenAll(tasks.Select(task => HandleBoundedAsync(task, token))).ConfigureAwait(false);

            return tasks.Count;
        }

        private async Task<List<ExternalTaskTopic>> ServedTopicsAsync(CancellationToken token)
        {
            await using var dbContext = contextFactory();

            var approved = await new GetApprovedProcessTopicsAllTenantsQuery(dbContext)
                .ExecuteAsync(token).ConfigureAwait(false);

            var served = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            foreach (var (tenantRegistryId, topicsJson) in approved)
            {
                var topics = string.IsNullOrWhiteSpace(topicsJson)
                    ? []
                    : JsonConvert.DeserializeObject<List<string>>(topicsJson) ?? [];

                foreach (var topic in topics.Where(t => executors.Any(e => e.Handles(t))))
                {
                    if (!served.TryGetValue(topic, out var tenants))
                    {
                        tenants = new HashSet<string>(StringComparer.Ordinal);
                        served[topic] = tenants;
                    }

                    tenants.Add(tenantMapper.ToEngineTenantId(tenantRegistryId));
                }
            }

            return
            [
                .. served.Select(pair => new ExternalTaskTopic(pair.Key, options.LockDuration, [.. pair.Value], null))
            ];
        }

        private async Task HandleBoundedAsync(ExternalTask task, CancellationToken token)
        {
            tenantMapper.TryToTenantRegistryId(task.TenantId, out var tenantRegistryId);
            var tenantGate = perTenant.GetOrAdd(tenantRegistryId,
                _ => new SemaphoreSlim(Math.Max(options.MaxConcurrencyPerTenant, 1)));

            await global.WaitAsync(token).ConfigureAwait(false);

            try
            {
                await tenantGate.WaitAsync(token).ConfigureAwait(false);

                try
                {
                    await HandleAsync(task, token).ConfigureAwait(false);
                }
                finally
                {
                    tenantGate.Release();
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"ProcessWorker: task {task.Id} on {task.TopicName} could not be handled " +
                          $"({ex.GetType().Name}); its lock will expire and the engine will redeliver it.");
            }
            finally
            {
                global.Release();
            }
        }

        private async Task HandleAsync(ExternalTask task, CancellationToken token)
        {
            if (!tenantMapper.TryToTenantRegistryId(task.TenantId, out var tenantRegistryId))
            {
                await FailTerminallyAsync(task, "The task belongs to a tenant Jube does not serve.", token)
                    .ConfigureAwait(false);

                return;
            }

            var executor = executors.FirstOrDefault(e => e.Handles(task.TopicName));

            if (executor is null)
            {
                await FailTerminallyAsync(task, "No step executor handles this topic.", token).ConfigureAwait(false);

                return;
            }

            await using var dbContext = contextFactory();
            var ledger = new ProcessStepLedgerRepository(dbContext, tenantRegistryId);

            var row = await ledger.TryBeginAsync(new ProcessStepLedger
            {
                TenantRegistryId = tenantRegistryId,
                ExternalTaskId = task.Id,
                Topic = task.TopicName,
                ProcessInstanceId = task.ProcessInstanceId,
                DefinitionKey = task.ProcessDefinitionKey,
                ActivityId = task.ActivityId,
                BusinessKey = task.BusinessKey,
                WorkerId = options.WorkerId
            }, token).ConfigureAwait(false);

            if (row is null)
            {
                var existing = await ledger.GetByExternalTaskIdAsync(task.Id, token).ConfigureAwait(false);

                if (existing is null)
                {
                    return;
                }

                switch ((ProcessStepStatus)existing.StatusId)
                {
                    case ProcessStepStatus.Completed:
                    case ProcessStepStatus.BpmnError:
                        await AcknowledgeAsync(ledger, existing, task, token).ConfigureAwait(false);

                        return;
                    case ProcessStepStatus.Failed:
                        if (await ledger.ResumeAsync(existing.Id, options.WorkerId, token).ConfigureAwait(false) == 0)
                        {
                            return;
                        }

                        row = existing;

                        break;
                    case ProcessStepStatus.Running:
                    default:
                        await ledger.UpdateOutcomeAsync(existing.Id, ProcessStepStatus.Failed, null,
                            ProcessErrorCodes.OutcomeUnknown,
                            "An earlier attempt did not record an outcome, so the step may or may not have run.",
                            token).ConfigureAwait(false);

                        await FailTerminallyAsync(task,
                                "The outcome of an earlier attempt is unknown; a person must decide.", token)
                            .ConfigureAwait(false);

                        await ledger.MarkAcknowledgedAsync(existing.Id, token).ConfigureAwait(false);

                        return;
                }
            }

            var outcome = await ExecuteAsync(task, tenantRegistryId, executor, token).ConfigureAwait(false);

            if (outcome is null)
            {
                return;
            }

            await ledger.UpdateOutcomeAsync(row.Id,
                outcome.Kind switch
                {
                    StepOutcomeKind.Completed => ProcessStepStatus.Completed,
                    StepOutcomeKind.BpmnError => ProcessStepStatus.BpmnError,
                    _ => ProcessStepStatus.Failed
                },
                outcome.Kind == StepOutcomeKind.Failed ? null : ProcessEventVariables.Serialise(outcome.Variables),
                outcome.Code, Trim(outcome.Message), token).ConfigureAwait(false);

            ProcessMetrics.Step(outcome.Kind switch
            {
                StepOutcomeKind.Completed => "completed",
                StepOutcomeKind.BpmnError => "bpmn_error",
                _ => "failed"
            });

            var saved = await ledger.GetByExternalTaskIdAsync(task.Id, token).ConfigureAwait(false);

            await AcknowledgeAsync(ledger, saved!, task, token).ConfigureAwait(false);
        }

        private async Task<StepOutcome?> ExecuteAsync(
            ExternalTask task, int tenantRegistryId, IStepExecutor executor, CancellationToken token)
        {
            var initiator = Text(task, InitiatorVariable);
            var runAs = Text(task, RunAsVariable);

            var identity = await identities.ResolveAsync(tenantRegistryId,
                    executor.IdentityModeFor(task.TopicName) == StepIdentityMode.Initiator ? initiator : runAs, token)
                .ConfigureAwait(false);

            if (identity is null)
            {
                return StepOutcome.BpmnError(ProcessErrorCodes.NotPermitted,
                    "The user this step runs as is missing, inactive or in another tenant.");
            }

            using var linked = CancellationTokenSource.CreateLinkedTokenSource(token);
            var leaseLost = false;

            // ReSharper disable AccessToDisposedClosure
            var extender = Task.Run(async () =>
            {
                var wait = options.LockDuration / 2;

                try
                {
                    while (!linked.IsCancellationRequested)
                    {
                        await Task.Delay(wait, linked.Token).ConfigureAwait(false);
                        await PlatformHoldGate.WaitAsync("ProcessWorker:LockExtender", linked.Token)
                            .ConfigureAwait(false);

                        using var run = lockExtenderJob.Start();

                        try
                        {
                            if (await source.ExtendLockAsync(task.Id, options.WorkerId, options.LockDuration,
                                    linked.Token).ConfigureAwait(false) is ExternalTaskCompletion.LeaseLost
                                or ExternalTaskCompletion.AlreadyCompleted)
                            {
                                run.Failed(new InvalidOperationException("The lock on the task was lost."));
                                leaseLost = true;
                                await linked.CancelAsync().ConfigureAwait(false);
                            }
                            else
                            {
                                run.Items(1);
                            }

                            wait = options.LockDuration / 2;
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            run.Failed(ex);
                            wait = options.LockDuration / 10;

                            log.Warn($"ProcessWorker: could not extend the lock on {task.Id} ({ex.GetType().Name}); " +
                                     "trying again shortly.");
                        }
                    }
                }
                // codeql[cs/empty-catch-block]
                catch (OperationCanceledException)
                {
                }
            }, CancellationToken.None);
            // ReSharper restore AccessToDisposedClosure

            try
            {
                return await executor.ExecuteAsync(
                        new StepContext(tenantRegistryId, task, identity, initiator, runAs), linked.Token)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return null;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"ProcessWorker: step {task.TopicName} failed with {ex.GetType().Name} " +
                         $"(task {task.Id}, instance {task.ProcessInstanceId}).");

                return StepOutcome.Failed(leaseLost
                    ? "The lock on the task was lost while the step ran."
                    : "The step failed.");
            }
            finally
            {
                await linked.CancelAsync().ConfigureAwait(false);
                await extender.ConfigureAwait(false);
            }
        }

        private async Task AcknowledgeAsync(
            ProcessStepLedgerRepository ledger, ProcessStepLedger row, ExternalTask task, CancellationToken token)
        {
            var variables = ProcessEventVariables.ToProcessVariables(ProcessEventVariables
                .Deserialise(row.ResultJson)
                .ToDictionary(pair => ProcessVariableNames.Prefix(task.ActivityId, pair.Key), pair => pair.Value,
                    StringComparer.Ordinal));

            var completion = (ProcessStepStatus)row.StatusId switch
            {
                ProcessStepStatus.Completed => await source.CompleteAsync(task.Id, options.WorkerId, variables, token)
                    .ConfigureAwait(false),
                ProcessStepStatus.BpmnError => await source.RaiseErrorAsync(task.Id, options.WorkerId,
                        row.ErrorCode ?? ProcessErrorCodes.StepRefused, row.Message, variables, token)
                    .ConfigureAwait(false),
                _ => await source.FailAsync(task.Id, options.WorkerId, row.Message ?? "The step failed.", null,
                    Math.Max((task.Retries ?? options.DefaultRetries) - 1, 0),
                    options.RetryBackOff * Math.Max(row.Attempts, 1), token).ConfigureAwait(false)
            };

            if (completion is ExternalTaskCompletion.Completed or ExternalTaskCompletion.AlreadyCompleted)
            {
                await ledger.MarkAcknowledgedAsync(row.Id, token).ConfigureAwait(false);
            }

            if (tenantMapper.TryToTenantRegistryId(task.TenantId, out var tenantRegistryId))
            {
                var caseId = ProcessChangeAnnouncer.CaseOf(task.BusinessKey);

                announcer?.AnnounceProcess(tenantRegistryId, caseId);

                if (task.TopicName.StartsWith(ProcessTopicCatalogue.DecisionPrefix, StringComparison.Ordinal)
                    || task.TopicName.StartsWith(ProcessTopicCatalogue.ToolPrefix, StringComparison.Ordinal))
                {
                    announcer?.AnnounceDecision(tenantRegistryId, caseId);
                }
            }
        }

        private Task<ExternalTaskCompletion> FailTerminallyAsync(ExternalTask task, string message,
            CancellationToken token)
        {
            return source.FailAsync(task.Id, options.WorkerId, message, null, 0, TimeSpan.Zero, token);
        }

        private static string? Text(ExternalTask task, string name)
        {
            return task.Variables.TryGetValue(name, out var variable) && variable.Type == ProcessVariableType.Text
                ? variable.Raw
                : null;
        }

        private static string? Trim(string? message)
        {
            return message is null || message.Length <= MaximumMessageCharacters
                ? message
                : message[..MaximumMessageCharacters];
        }
    }
}