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
using System.Diagnostics;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Query.GetApprovedProcessTopicsAllTenantsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.ProcessMonitoring;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Process;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json;

namespace Jube.Service.Repository.ProcessMonitoring
{
    public sealed class ProcessMonitoringService
    {
        public const int ViewPermission = 86;
        public const int RequeuePermission = 84;
        public const int MaximumOutboxRows = 200;

        private static readonly int[] viewPermissions = [ViewPermission];
        private static readonly int[] requeuePermissions = [RequeuePermission];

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

        private ProcessMonitoringService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IProcessEngine engine, IProcessTenantMapper tenantMapper,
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
            this.engine = engine;
            this.tenantMapper = tenantMapper;
        }

        public static IReadOnlyList<int> RequiredPermissions => viewPermissions;

        public static IReadOnlyList<int> RequeuePermissions => requeuePermissions;

        public static Task<ProcessMonitoringService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, IProcessEngine engine,
            IProcessTenantMapper tenantMapper,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, engine, tenantMapper,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessMonitoringService> CreateAsync(DbContext dbContext, string? userName,
            ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, IProcessEngine engine,
            IProcessTenantMapper tenantMapper, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessMonitoringResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessMonitoring.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessMonitoringResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessMonitoring.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessMonitoringResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessMonitoringService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog,
                serviceChangeBus, engine, tenantMapper, strings);
        }

        [Description("Reports the health of the process engine and of Jube's process machinery for the caller's " +
                     "tenant in one view: whether the engine answers and how fast, running and finished instances, " +
                     "open incidents, the external task backlog per topic with the oldest wait, the event queue " +
                     "depth and dead letters, step outcomes in the last 24 hours, enabled hooks, instances started " +
                     "per process, and this node's counters. Read-only.")]
        [ServiceOperation("ProcessMonitoringGetEngineStatus", OperationKind.Read, Idempotent = true)]
        public Task<ProcessMonitoringStatusDto> GetStatusAsync(CancellationToken token = default)
        {
            return RunAsync("GetStatus", viewPermissions, async _ =>
            {
                var status = new ProcessMonitoringStatusDto
                {
                    Outbox = await OutboxSummaryAsync(token).ConfigureAwait(false),
                    Steps = await StepSummaryAsync(token).ConfigureAwait(false),
                    Emissions = await EmissionSummaryAsync(token).ConfigureAwait(false),
                    DecisionLog = await DecisionLogSummaryAsync(token).ConfigureAwait(false),
                    EnabledHooks = await new ProcessHookRepository(dbContext, tenantRegistryId, userName)
                        .CountEnabledAsync(token).ConfigureAwait(false),
                    Definitions = await DefinitionSummariesAsync(token).ConfigureAwait(false),
                    Metrics = Metrics()
                };

                var stopwatch = Stopwatch.StartNew();

                try
                {
                    var health = await engine.CheckHealthAsync(token).ConfigureAwait(false);

                    status.Engine = new ProcessMonitoringEngineStatusDto
                    {
                        Reachable = health.Reachable,
                        Authenticated = health.Authenticated,
                        Version = health.Version,
                        RoundTripMilliseconds = stopwatch.ElapsedMilliseconds,
                        Problem = health.Reachable
                            ? health.Authenticated ? null : "The engine refused the service credentials."
                            : "The engine could not be reached."
                    };
                }
                catch (ProcessEngineException ex)
                {
                    log.Warn($"ProcessMonitoring.GetStatus: the health call failed ({ex.GetType().Name}).");

                    status.Engine = new ProcessMonitoringEngineStatusDto
                    {
                        Reachable = false,
                        RoundTripMilliseconds = stopwatch.ElapsedMilliseconds,
                        Problem = "The engine could not be reached."
                    };
                }

                if (status.Engine is not { Reachable: true, Authenticated: true })
                {
                    return status;
                }

                var (load, backlog) = await LoadAsync(token).ConfigureAwait(false);

                status.Load = load;
                status.Backlog = backlog;

                return status;
            });
        }

        [Description("Lists the external task backlog for each topic the caller's tenant has approved: tasks " +
                     "waiting, tasks a worker holds, and how many seconds the longest-waiting task has waited. A " +
                     "growing oldest wait means the worker is not keeping up. Empty when the engine cannot be asked. " +
                     "Read-only.")]
        [ServiceOperation("ProcessMonitoringGetBacklog", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessMonitoringBacklogDto>> GetBacklogAsync(CancellationToken token = default)
        {
            return RunAsync("GetBacklog", viewPermissions,
                async _ => (await LoadAsync(token).ConfigureAwait(false)).Backlog);
        }

        [Description("Lists the events waiting to be matched to process hooks, newest first, optionally only those " +
                     "with one status (1 pending, 2 processing, 3 done, 4 dead), with attempts, reason code and " +
                     "how many hooks fired. Dead rows are the ones that need a person. Read-only.")]
        [ServiceOperation("ProcessMonitoringListOutbox", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessMonitoringOutboxRowDto>> ListOutboxAsync(
            [Description("Optional status filter: 1 pending, 2 processing, 3 done, 4 dead.")]
            int? status,
            CancellationToken token = default)
        {
            return RunAsync("ListOutbox", viewPermissions, async op =>
            {
                if (status is < 1 or > 4)
                {
                    throw Invalid("Status", ProcessMonitoringResources.OutboxStatusInvalid, "StatusInvalid");
                }

                var rows = await new ProcessOutboxRepository(dbContext, tenantRegistryId)
                    .GetByStatusIdOrderByIdDescAsync((short?)status, MaximumOutboxRows, token)
                    .ConfigureAwait(false);

                op.Rows(rows.Count);

                return rows.Select(r => new ProcessMonitoringOutboxRowDto
                {
                    Id = r.Id,
                    EventKind = r.EventKindId,
                    BusinessKey = r.BusinessKey,
                    Status = r.StatusId,
                    Attempts = r.Attempts,
                    ReasonCode = r.ReasonCode,
                    CreatedDate = r.CreatedDate,
                    NextAttemptDate = r.NextAttemptDate,
                    HooksMatched = r.HooksMatched,
                    HooksFired = r.HooksFired
                }).ToList();
            });
        }

        [Description("Lists the attempts to hand platform events to the process machinery, newest first, optionally " +
                     "only those with one status (1 recorded, 2 failed, 3 skipped), only the problems, or one " +
                     "business key such as a case id, each with the event as it was. Use it to find an event that " +
                     "should have started or advanced a process and did not. Read-only.")]
        [ServiceOperation("ProcessMonitoringListEmission", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessMonitoringEmissionDto>> ListEmissionsAsync(
            [Description("Optional status filter: 1 recorded, 2 failed, 3 skipped.")]
            int? status,
            [Description("True to list only failed and skipped emissions.")]
            bool problemsOnly,
            [Description("Optional business key, such as a case id.")]
            string? businessKey,
            CancellationToken token = default)
        {
            return RunAsync("ListEmissions", viewPermissions, async op =>
            {
                if (status is < 1 or > 3)
                {
                    throw Invalid("Status", ProcessMonitoringResources.EmissionStatusInvalid, "StatusInvalid");
                }

                var rows = await new ProcessEmissionRepository(dbContext, tenantRegistryId)
                    .GetByStatusIdBusinessKeyOrderByIdDescAsync((short?)status,
                        problemsOnly, string.IsNullOrWhiteSpace(businessKey) ? null : businessKey.Trim(),
                        MaximumOutboxRows, token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return rows.Select(r => new ProcessMonitoringEmissionDto
                {
                    Id = r.Id,
                    EventKind = r.EventKindId,
                    BusinessKey = r.BusinessKey,
                    Status = r.StatusId,
                    OutboxId = r.OutboxId,
                    ReasonCode = r.ReasonCode,
                    EventJson = r.EventJson,
                    CreatedDate = r.CreatedDate
                }).ToList();
            });
        }

        [Description("Returns this node's process counters since it started: instances started, steps completed, " +
                     "ended with a modelled error or failed, and events handled, held back, retried or dead. The " +
                     "counters are per node and reset on restart. Read-only.")]
        [ServiceOperation("ProcessMonitoringGetMetrics", OperationKind.Read, Idempotent = true)]
        public Task<ProcessMonitoringMetricsDto> GetMetricsAsync(CancellationToken token = default)
        {
            return RunAsync("GetMetrics", viewPermissions, _ => Task.FromResult(Metrics()));
        }

        [Description("Puts one dead process outbox row (an event that gave up after its attempts) back to be " +
                     "sent again. Refused when the row is not dead.")]
        [ServiceOperation("ProcessMonitoringRequeueOutbox", OperationKind.Write, Idempotent = true)]
        public Task RequeueOutboxAsync(
            [Description("Numeric identifier of the outbox row, from ProcessMonitoringListOutbox.")]
            long id,
            CancellationToken token = default)
        {
            return RunAsync("RequeueOutbox", requeuePermissions, async op =>
            {
                var updated = await new ProcessOutboxRepository(dbContext, tenantRegistryId)
                    .RequeueDeadAsync(id, token).ConfigureAwait(false);

                if (updated == 0)
                {
                    throw new ConflictException(strings[ProcessMonitoringResources.OnlyDeadEventRequeued]);
                }

                op.Entity((int)Math.Min(id, int.MaxValue));
                op.Updated();

                return true;
            });
        }

        private static ProcessMonitoringMetricsDto Metrics()
        {
            var snapshot = ProcessMetrics.Snapshot();

            return new ProcessMonitoringMetricsDto
            {
                Since = snapshot.Since,
                InstancesStarted = snapshot.InstancesStarted,
                StepsCompleted = snapshot.StepsCompleted,
                StepsModelledError = snapshot.StepsBpmnError,
                StepsFailed = snapshot.StepsFailed,
                EventsDone = snapshot.EventsDone,
                EventsDeferred = snapshot.EventsDeferred,
                EventsRetried = snapshot.EventsRetried,
                EventsDead = snapshot.EventsDead
            };
        }

        private async Task<ProcessMonitoringOutboxSummaryDto> OutboxSummaryAsync(CancellationToken token)
        {
            var repository = new ProcessOutboxRepository(dbContext, tenantRegistryId);
            var counts = await repository.CountByStatusAsync(token).ConfigureAwait(false);
            var oldest = await repository.GetOldestPendingCreatedDateAsync(token).ConfigureAwait(false);

            return new ProcessMonitoringOutboxSummaryDto
            {
                Pending = Count(ProcessOutboxStatus.Pending),
                Processing = Count(ProcessOutboxStatus.Processing),
                Done = Count(ProcessOutboxStatus.Done),
                Dead = Count(ProcessOutboxStatus.Dead),
                OldestPendingSeconds = oldest is null
                    ? null
                    : (long)Math.Max((DateTime.UtcNow - oldest.Value).TotalSeconds, 0)
            };

            int Count(ProcessOutboxStatus status)
            {
                return counts.GetValueOrDefault((short)status);
            }
        }

        private async Task<ProcessMonitoringEmissionSummaryDto> EmissionSummaryAsync(CancellationToken token)
        {
            var counts = await new ProcessEmissionRepository(dbContext, tenantRegistryId).CountByStatusAsync(token)
                .ConfigureAwait(false);

            return new ProcessMonitoringEmissionSummaryDto
            {
                Recorded = counts.GetValueOrDefault((short)ProcessEmissionStatus.Recorded),
                Failed = counts.GetValueOrDefault((short)ProcessEmissionStatus.Failed),
                Skipped = counts.GetValueOrDefault((short)ProcessEmissionStatus.Skipped)
            };
        }

        private async Task<ProcessMonitoringDecisionLogSummaryDto> DecisionLogSummaryAsync(CancellationToken token)
        {
            var repository = new ProcessDecisionLogRepository(dbContext, tenantRegistryId);

            return new ProcessMonitoringDecisionLogSummaryDto
            {
                Outstanding = await repository.CountOutstandingAsync(token).ConfigureAwait(false),
                Exhausted = await repository.CountExhaustedAsync(ProcessDecisionRecorder.MaximumAttempts, token)
                    .ConfigureAwait(false)
            };
        }

        private async Task<ProcessMonitoringStepSummaryDto> StepSummaryAsync(CancellationToken token)
        {
            var (recent, running, unacknowledged) = await new ProcessStepLedgerRepository(dbContext, tenantRegistryId)
                .GetSummarySinceAsync(DateTime.UtcNow.AddDays(-1), token).ConfigureAwait(false);

            return new ProcessMonitoringStepSummaryDto
            {
                Completed = recent.GetValueOrDefault((short)ProcessStepStatus.Completed),
                ModelledErrors = recent.GetValueOrDefault((short)ProcessStepStatus.BpmnError),
                Failed = recent.GetValueOrDefault((short)ProcessStepStatus.Failed),
                Running = running,
                Unacknowledged = unacknowledged
            };
        }

        private async Task<List<ProcessMonitoringDefinitionSummaryDto>> DefinitionSummariesAsync(
            CancellationToken token)
        {
            var definitions = (await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                .ListAsync(token).ConfigureAwait(false)).Where(d => d.KindId == 1).ToList();

            var versions = await new ProcessDefinitionVersionRepository(dbContext, userName)
                .ListByDefinitionIdsAsync([.. definitions.Select(d => d.Id)], token).ConfigureAwait(false);

            var summaries = (await new ProcessInstanceRepository(dbContext, tenantRegistryId)
                    .GetSummariesAsync(token).ConfigureAwait(false))
                .ToDictionary(s => s.DefinitionKey, StringComparer.Ordinal);

            return
            [
                .. definitions.Select(d =>
                {
                    var approved = versions.Where(v => v.ProcessDefinitionId == d.Id
                                                       && v.StatusId == (byte)ProcessDefinitionVersionStatus.Approved)
                        .OrderByDescending(v => v.VersionNumber).FirstOrDefault();

                    summaries.TryGetValue(d.DefinitionKey, out var summary);

                    return new ProcessMonitoringDefinitionSummaryDto
                    {
                        DefinitionKey = d.DefinitionKey,
                        DefinitionName = d.Name,
                        ApprovedVersion = approved?.VersionNumber,
                        InstancesStarted = summary?.Count ?? 0,
                        LastStarted = summary?.Last
                    };
                }).OrderBy(d => d.DefinitionKey, StringComparer.Ordinal)
            ];
        }

        private async Task<(ProcessMonitoringLoadDto? Load, List<ProcessMonitoringBacklogDto> Backlog)> LoadAsync(
            CancellationToken token)
        {
            var approved = await new GetApprovedProcessTopicsAllTenantsQuery(dbContext)
                .ExecuteAsync(token).ConfigureAwait(false);

            var topics = approved.Where(a => a.TenantRegistryId == tenantRegistryId)
                .SelectMany(a => string.IsNullOrWhiteSpace(a.TopicsJson)
                    ? []
                    : JsonConvert.DeserializeObject<List<string>>(a.TopicsJson) ?? [])
                .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

            try
            {
                var load = await engine.GetLoadAsync(tenantMapper.ToEngineTenantId(tenantRegistryId), topics, token)
                    .ConfigureAwait(false);

                var now = DateTimeOffset.UtcNow;

                return (new ProcessMonitoringLoadDto
                {
                    ActiveInstances = load.ActiveInstances,
                    CompletedLastDay = load.CompletedLastDay,
                    OpenIncidents = load.OpenIncidents
                }, [
                    .. load.Topics.Select(t => new ProcessMonitoringBacklogDto
                    {
                        Topic = t.Topic,
                        Waiting = t.Waiting,
                        Locked = t.Locked,
                        OldestWaiting = t.OldestWaiting,
                        OldestWaitingSeconds = t.OldestWaiting is null
                            ? null
                            : (long)Math.Max((now - t.OldestWaiting.Value).TotalSeconds, 0)
                    })
                ]);
            }
            catch (ProcessEngineException ex)
            {
                log.Warn($"ProcessMonitoring: the engine could not be asked for load ({ex.GetType().Name}).");

                return (null, []);
            }
        }

        private async Task<T> RunAsync<T>(string operation, int[] required, Func<OperationScope, Task<T>> action)
        {
            using var op = OperationScope.Start("ProcessMonitoring", operation, userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted($"ProcessMonitoring.{operation}", required);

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
                log.Error($"ProcessMonitoring.{operation}: unexpected failure user={userName}", ex);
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

            throw new ForbiddenException(strings[ProcessMonitoringResources.PermissionDenied], required);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn(
                    $"ProcessMonitoring: validation failed user={userName} props=[{propertyName}] code={errorCode}");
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