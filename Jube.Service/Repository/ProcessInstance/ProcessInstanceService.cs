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
using System.Text.RegularExpressions;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Repository.CaseWorkflowFormEntry;
using Jube.Dto.Repository.ProcessInstance;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Resources;
using Jube.Service.Agent;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Repository.ProcessOffer;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ProcessInstance
{
    public sealed partial class ProcessInstanceService
    {
        public const int StartPermission = 82;
        public const int MaximumVariableValueCharacters = ProcessVariable.MaxTextCharacters;
        public const int MaximumListed = 100;
        public const int AdministerIncidentsPermission = 84;
        public const int MaximumVariablesShown = 100;
        public const int MaximumVariableCharactersShown = 500;
        public const int RetryAttempts = 3;
        public const string AskJoobyStartedVia = "ask-jooby";
        public const string ApiStartedVia = "api";
        public const string ActivationRuleStartedVia = "activation-rule";
        public const string ManualStartsPerMinuteSetting = "ProcessManualMaxStartsPerMinute";
        public const string ManualConcurrentInstancesSetting = "ProcessManualMaxConcurrentInstances";
        public const int DefaultManualStartsPerMinute = 60;
        public const int DefaultManualConcurrentInstances = 200;
        public const string UiStartedVia = "ui";

        private static readonly int[] startPermissions = [StartPermission];
        private static readonly int[] incidentPermissions = [AdministerIncidentsPermission];

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly DynamicEnvironment.DynamicEnvironment? dynamicEnvironment;
        private readonly IProcessEngine engine;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizerFactory stringLocalizerFactory;
        private readonly IStringLocalizer strings;
        private readonly IProcessTenantMapper tenantMapper;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessInstanceService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IProcessEngine engine, IProcessTenantMapper tenantMapper,
            DynamicEnvironment.DynamicEnvironment? dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IStringLocalizer strings)
        {
            this.stringLocalizerFactory = stringLocalizerFactory;
            this.strings = strings;
            this.dynamicEnvironment = dynamicEnvironment;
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

        public static IReadOnlyList<int> RequiredPermissions => startPermissions;

        public static IReadOnlyList<int> IncidentPermissions => incidentPermissions;

        public static Task<ProcessInstanceService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, IProcessEngine engine,
            IProcessTenantMapper tenantMapper,
            DynamicEnvironment.DynamicEnvironment? dynamicEnvironment = null,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, engine, tenantMapper,
                LogManager.GetLogger("Jube.Audit"), dynamicEnvironment, token);
        }

        internal static async Task<ProcessInstanceService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, IProcessEngine engine,
            IProcessTenantMapper tenantMapper, ILog auditLog,
            DynamicEnvironment.DynamicEnvironment? dynamicEnvironment = null,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessInstanceResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessInstance.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessInstanceResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessInstance.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessInstanceResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessInstanceService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log, auditLog,
                serviceChangeBus, engine, tenantMapper, dynamicEnvironment, stringLocalizerFactory,
                strings);
        }

        [Description(
            "Starts one instance of an approved BPMN process on the process engine, for the caller. The caller must hold every permission the process requires. A business key says what the instance is about, such as a case id, and a request id makes repeating the call start nothing new. Variables are text, at most 40.")]
        [ServiceOperation("ProcessInstanceStart", OperationKind.Write)]
        public Task<ProcessInstanceStartResultDto> StartAsync(ProcessInstanceStartRequestDto request,
            CancellationToken token = default)
        {
            return StartFromAsync(request, null, token);
        }

        public Task<ProcessInstanceStartResultDto> StartFromAsync(
            ProcessInstanceStartRequestDto request, string? startedVia, CancellationToken token = default)
        {
            return StartFromAsync(request, startedVia, null, token);
        }

        public Task<ProcessInstanceStartResultDto> StartFromAsync(
            ProcessInstanceStartRequestDto request, string? startedVia,
            Func<CaseWorkflowFormEntryDto, Task<CaseWorkflowFormEntryDto>>? submit,
            CancellationToken token = default)
        {
            return RunAsync("Start", startPermissions, async op =>
            {
                var definitionKey = request.DefinitionKey?.Trim() ?? string.Empty;

                if (definitionKey.Length is 0 or > 64)
                {
                    throw Invalid("DefinitionKey", ProcessInstanceResources.DefinitionKeyLength, "DefinitionKeyLength");
                }

                var businessKey = string.IsNullOrWhiteSpace(request.BusinessKey)
                    ? Guid.NewGuid().ToString("N")
                    : request.BusinessKey.Trim();

                if (businessKey.Length > ProcessEventCatalogue.MaximumBusinessKeyCharacters)
                {
                    throw Invalid("BusinessKey", ProcessInstanceResources.BusinessKeyMaxLength,
                        "BusinessKeyMaximumLength", ProcessEventCatalogue.MaximumBusinessKeyCharacters);
                }

                var variables = ValidateVariables(request.Variables ?? [],
                    int.TryParse(businessKey, NumberStyles.None, CultureInfo.InvariantCulture, out _));

                await EnforceOfferAndLimitsAsync(definitionKey, businessKey, token).ConfigureAwait(false);

                var dedupKey = ProcessStarter.ManualDedupKey(userName, request.RequestId ?? Guid.NewGuid());

                await EnforceCapsAsync(definitionKey, dedupKey, token).ConfigureAwait(false);

                if (int.TryParse(businessKey, NumberStyles.None, CultureInfo.InvariantCulture, out var businessCaseId))
                {
                    variables["caseId"] = businessCaseId.ToString(CultureInfo.InvariantCulture);
                }

                if (request.Entry is not null)
                {
                    await AddStartFormVariablesAsync(definitionKey, businessKey, request.Entry, submit, dedupKey,
                        variables, token).ConfigureAwait(false);
                }

                var started = await new ProcessStarter(dbContext, tenantRegistryId, engine, tenantMapper,
                        ProcessChangeAnnouncer.For(serviceChangeBus))
                    .StartAsync(new StartProcessCommand(
                            definitionKey, businessKey, dedupKey,
                            variables, userName, permissionValidation.HoldsAll,
                            StartedVia: AgentInvocationScope.Active ? AskJoobyStartedVia : startedVia ?? ApiStartedVia),
                        token).ConfigureAwait(false);

                op.Entity((int)Math.Min(started.InstanceId, int.MaxValue));

                if (!started.AlreadyStarted)
                {
                    op.Created();
                }

                return new ProcessInstanceStartResultDto
                {
                    InstanceId = started.InstanceId,
                    DefinitionKey = started.DefinitionKey,
                    BusinessKey = started.BusinessKey,
                    AlreadyStarted = started.AlreadyStarted
                };
            });
        }

        [Description(
            "Lists the process instances Jube started that the caller is permitted to see, newest first, optionally for one business key (for example a case id) or one process, with the engine's state for each. A state of UNKNOWN means the engine could not be asked. Read-only.")]
        [ServiceOperation("ProcessInstanceList", OperationKind.Read, Idempotent = true)]
        public Task<List<ProcessInstanceDto>> ListAsync(
            [Description("Only instances started for exactly this business key, for example a case id; null or " +
                         "empty means any business key.")]
            string? businessKey,
            [Description("Only instances of the process with exactly this definition key; null or empty means any " +
                         "process.")]
            string? definitionKey,
            CancellationToken token = default)
        {
            return RunAsync("List", startPermissions, async op =>
            {
                var rows = await new ProcessInstanceRepository(dbContext, tenantRegistryId)
                    .ListAsync(string.IsNullOrWhiteSpace(businessKey) ? null : businessKey.Trim(),
                        string.IsNullOrWhiteSpace(definitionKey) ? null : definitionKey.Trim(), MaximumListed * 3,
                        token).ConfigureAwait(false);

                var versionRepository = new ProcessDefinitionVersionRepository(dbContext, userName);
                var versions = new List<Data.Poco.ProcessDefinitionVersion>();

                foreach (var id in rows.Select(r => r.DefinitionVersionId).Distinct())
                {
                    var version = await versionRepository.GetByIdAsync(id, token).ConfigureAwait(false);

                    if (version is not null)
                    {
                        versions.Add(version);
                    }
                }

                var visible = versions
                    .Where(v => permissionValidation.HoldsAll(
                        ProcessDefinitionMapper.ToIntList(v.RequiredPermissionsJson)))
                    .Select(v => v.Id)
                    .ToHashSet();

                var shown = rows.Where(r => visible.Contains(r.DefinitionVersionId)).Take(MaximumListed).ToList();
                var states = await StatesAsync(shown, businessKey, definitionKey, token).ConfigureAwait(false);

                op.Rows(shown.Count);

                var names = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                    .GetNamesByDefinitionKeysAsync([.. shown.Select(r => r.DefinitionKey)], token)
                    .ConfigureAwait(false);

                return shown.Select(r =>
                {
                    states.TryGetValue(r.EngineInstanceId ?? string.Empty, out var summary);

                    return new ProcessInstanceDto
                    {
                        InstanceId = r.Id,
                        DefinitionKey = r.DefinitionKey,
                        BusinessKey = r.BusinessKey,
                        StartedUser = r.StartedUser,
                        HookId = r.HookId,
                        CreatedDate = r.CreatedDate,
                        State = summary?.State ?? "UNKNOWN",
                        EndTime = summary?.EndTime,
                        DefinitionName = names.GetValueOrDefault(r.DefinitionKey),
                        StartedVia = r.StartedVia
                    };
                }).ToList();
            });
        }

        [Description("Traces one process instance: the version it runs, the engine's state, the activities in " +
                     "the order they ran with the ones still waiting, incidents with their activity and message, the " +
                     "steps Jube ran with outcome code, attempts and whether the engine was told, and the instance " +
                     "variables. Use it to say where an instance is stuck and why. Only instances of processes the " +
                     "caller may start are visible. Read-only.")]
        [ServiceOperation("ProcessInstanceGet", OperationKind.Read, Idempotent = true)]
        public Task<ProcessInstanceDetailDto> GetAsync(
            [Description("The Jube process instance id, from ProcessInstanceList.")]
            long instanceId,
            CancellationToken token = default)
        {
            return RunAsync("Get", startPermissions, async op =>
            {
                var (row, version) = await RequireVisibleAsync(instanceId, token).ConfigureAwait(false);
                var detail = new ProcessInstanceDetailDto
                {
                    Instance = new ProcessInstanceDto
                    {
                        InstanceId = row.Id,
                        DefinitionKey = row.DefinitionKey,
                        BusinessKey = row.BusinessKey,
                        StartedUser = row.StartedUser,
                        HookId = row.HookId,
                        CreatedDate = row.CreatedDate,
                        StartedVia = row.StartedVia,
                        DefinitionName = (await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                                .GetNamesByDefinitionKeysAsync([row.DefinitionKey], token).ConfigureAwait(false))
                            .GetValueOrDefault(row.DefinitionKey)
                    },
                    DiagramXml = version.Content,
                    VersionNumber = version.VersionNumber
                };

                var steps = row.EngineInstanceId is null
                    ? []
                    : await new ProcessStepLedgerRepository(dbContext, tenantRegistryId)
                        .GetByProcessInstanceIdOrderByIdDescAsync(row.EngineInstanceId, 200, token)
                        .ConfigureAwait(false);

                detail.Steps =
                [
                    .. steps.OrderBy(s => s.Id).Select(s => new ProcessInstanceStepDto
                    {
                        Topic = s.Topic,
                        ActivityId = s.ActivityId,
                        Status = s.StatusId,
                        Attempts = s.Attempts,
                        ErrorCode = s.ErrorCode,
                        StartedDate = s.StartedDate,
                        FinishedDate = s.FinishedDate,
                        AcknowledgedDate = s.AcknowledgedDate,
                        CorrelationId = s.Topic.StartsWith(ProcessTopicCatalogue.AgentPrefix, StringComparison.Ordinal)
                            ? $"process:{s.ProcessInstanceId}:{s.ExternalTaskId}"
                            : null
                    })
                ];

                if (row.EngineInstanceId is null)
                {
                    detail.EngineReachable = false;

                    return detail;
                }

                try
                {
                    var found = await engine.FindInstancesAsync(tenantMapper.ToEngineTenantId(tenantRegistryId),
                        row.BusinessKey, row.DefinitionKey, MaximumListed, token).ConfigureAwait(false);

                    var summary = found.FirstOrDefault(f => f.Id == row.EngineInstanceId);

                    detail.Instance.State = summary?.State ?? "UNKNOWN";
                    detail.Instance.EndTime = summary?.EndTime;

                    detail.Activities =
                    [
                        .. (await engine.GetActivityHistoryAsync(row.EngineInstanceId, token)
                            .ConfigureAwait(false)).Select(a => new ProcessInstanceActivityDto
                        {
                            ActivityId = a.ActivityId,
                            Name = a.ActivityName,
                            Type = a.ActivityType,
                            Cancelled = a.Cancelled,
                            StartTime = a.StartTime,
                            EndTime = a.EndTime
                        })
                    ];

                    var mayRetry = permissionValidation.Holds(AdministerIncidentsPermission);

                    detail.Incidents =
                    [
                        .. (await engine.GetIncidentsAsync(row.EngineInstanceId, token)
                            .ConfigureAwait(false)).Select(i => new ProcessInstanceIncidentDto
                        {
                            Id = i.Id,
                            Type = i.IncidentType,
                            Message = i.Message,
                            ActivityId = i.ActivityId,
                            Timestamp = i.Timestamp,
                            Open = i.Open,
                            CanRetry = mayRetry && i is { Open: true, ExternalTaskId: not null }
                        })
                    ];

                    detail.Variables =
                    [
                        .. (await engine.GetVariablesAsync(row.EngineInstanceId,
                            MaximumVariablesShown + 20, token).ConfigureAwait(false))
                        .Where(v => !v.Key.StartsWith("jube", StringComparison.OrdinalIgnoreCase))
                        .OrderBy(v => v.Key, StringComparer.Ordinal)
                        .Take(MaximumVariablesShown)
                        .Select(v => new ProcessInstanceVariableDto
                        {
                            Name = v.Key,
                            TypeId = (int)v.Value.Type,
                            Value = v.Value.Raw is { Length: > MaximumVariableCharactersShown } raw
                                ? raw[..MaximumVariableCharactersShown]
                                : v.Value.Raw
                        })
                    ];
                }
                catch (ProcessEngineException ex)
                {
                    log.Warn($"ProcessInstance.Get: the engine could not be asked ({ex.GetType().Name}).");
                    detail.EngineReachable = false;
                }

                op.Entity((int)Math.Min(instanceId, int.MaxValue));

                return detail;
            });
        }

        [Description("Cancels a running process instance, asking the engine to stop it and recording the " +
                     "reason. The reason is required. Refused when the instance is not running; a cancelled " +
                     "instance cannot be resumed.")]
        [ServiceOperation("ProcessInstanceCancel", OperationKind.Write)]
        public Task CancelAsync(
            [Description("Numeric identifier of the instance, from ProcessInstanceList.")]
            long instanceId,
            [Description("Why the instance is cancelled, 1 to 2000 characters. Required.")]
            string? reason,
            CancellationToken token = default)
        {
            return RunAsync("Cancel", incidentPermissions, async op =>
            {
                var note = reason?.Trim() ?? string.Empty;

                if (note.Length is 0 or > 2000)
                {
                    throw Invalid("Reason", ProcessInstanceResources.CancelReasonRequired, "ReasonLength");
                }

                var instances = new ProcessInstanceRepository(dbContext, tenantRegistryId);
                var row = await instances.GetByIdAsync(instanceId, token).ConfigureAwait(false)
                          ?? throw new NotFoundException(strings[ProcessInstanceResources.InstanceNotFound]);

                if (row.StateId != ProcessCompletionPolicy.Running)
                {
                    throw new ConflictException(strings[ProcessInstanceResources.InstanceNotRunning]);
                }

                if (!string.IsNullOrEmpty(row.EngineInstanceId))
                {
                    try
                    {
                        await engine.CancelInstanceAsync(row.EngineInstanceId, note, token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        log.Warn($"ProcessInstance.Cancel: instance {instanceId} is cancelled in Jube, but the " +
                                 $"engine could not be told ({ex.GetType().Name}).");
                    }
                }

                await instances.MarkEndedAsync(instanceId, ProcessCompletionPolicy.Cancelled, userName, note, token)
                    .ConfigureAwait(false);

                op.Entity((int)Math.Min(instanceId, int.MaxValue));
                op.Updated();

                return true;
            });
        }

        [Description("Retries the failed step of a process instance that has an incident, so the engine tries " +
                     "it again.")]
        [ServiceOperation("ProcessInstanceRetryIncident", OperationKind.Write)]
        public Task RetryIncidentAsync(
            [Description("Numeric identifier of the instance.")]
            long instanceId,
            [Description("Identifier of the incident, from ProcessInstanceGet.")]
            string incidentId,
            CancellationToken token = default)
        {
            return RunAsync("RetryIncident", incidentPermissions, async op =>
            {
                var (row, _) = await RequireVisibleAsync(instanceId, token).ConfigureAwait(false);

                if (row.EngineInstanceId is null)
                {
                    throw new ConflictException(strings[ProcessInstanceResources.InstanceNotConfirmed]);
                }

                var incident = (await engine.GetIncidentsAsync(row.EngineInstanceId, token).ConfigureAwait(false))
                               .FirstOrDefault(i => i.Id == incidentId)
                               ?? throw new NotFoundException(strings[ProcessInstanceResources.IncidentNotFound]);

                if (!incident.Open || incident.ExternalTaskId is null)
                {
                    throw new ConflictException(strings[ProcessInstanceResources.IncidentNotRetryable]);
                }

                await engine.SetExternalTaskRetriesAsync(incident.ExternalTaskId, RetryAttempts, token)
                    .ConfigureAwait(false);

                op.Entity((int)Math.Min(instanceId, int.MaxValue));
                op.Updated();

                return true;
            });
        }

        private async Task EnforceOfferAndLimitsAsync(string definitionKey, string businessKey, CancellationToken token)
        {
            var offers = await ProcessOfferService.CreateAsync(dbContext, userName, log, stringLocalizerFactory,
                    serviceChangeBus, auditLog, dynamicEnvironment, token)
                .ConfigureAwait(false);

            var caseContext = int.TryParse(businessKey, NumberStyles.None, CultureInfo.InvariantCulture, out var caseId)
                ? await offers.FindCaseAsync(caseId, token).ConfigureAwait(false)
                : null;

            if (caseContext is not null)
            {
                var offered = await offers.OfferedAsync(caseContext, token).ConfigureAwait(false);

                if (offered.All(o => o.DefinitionKey != definitionKey))
                {
                    throw new ConflictException(offered.Count == 0
                        ? "No process is offered for this case in its current status, so none can be started on it."
                        : $"'{definitionKey}' is not offered for this case in its current status. The processes " +
                          $"offered are: {string.Join(", ", offered.Select(o => o.DefinitionName))}.");
                }
            }

            if (!AgentInvocationScope.Active)
            {
                return;
            }

            if (caseContext is not null)
            {
                if (caseContext.Closed)
                {
                    throw new ConflictException(strings[ProcessInstanceResources.CaseClosed]);
                }

                if (caseContext.Locked && !string.IsNullOrEmpty(caseContext.LockedUser)
                                       && !string.Equals(caseContext.LockedUser, userName,
                                           StringComparison.OrdinalIgnoreCase))
                {
                    throw new ConflictException(string.Format(strings[ProcessInstanceResources.CaseLockedToAnother],
                        caseContext.LockedUser));
                }
            }

            var running = await new ProcessInstanceRepository(dbContext, tenantRegistryId)
                .ExistsByBusinessKeyDefinitionKeyStateIdAsync(businessKey, definitionKey,
                    ProcessCompletionPolicy.Running, token).ConfigureAwait(false);

            if (running && !await ReEntrantAsync(definitionKey, token).ConfigureAwait(false))
            {
                throw new ConflictException(string.Format(strings[ProcessInstanceResources.AlreadyRunning],
                    definitionKey));
            }
        }

        private async Task EnforceCapsAsync(string definitionKey, string dedupKey, CancellationToken token)
        {
            var instances = new ProcessInstanceRepository(dbContext, tenantRegistryId);

            if (await instances.GetByDedupKeyAsync(dedupKey, token).ConfigureAwait(false) is not null)
            {
                return;
            }

            var perMinute = ReadCap(ManualStartsPerMinuteSetting, DefaultManualStartsPerMinute);
            var concurrent = ReadCap(ManualConcurrentInstancesSetting, DefaultManualConcurrentInstances);

            if (await instances.CountManualStartedSinceAsync(definitionKey, DateTime.UtcNow.AddMinutes(-1), token)
                    .ConfigureAwait(false) >= perMinute
                || await instances.CountRunningAsync(definitionKey, token).ConfigureAwait(false) >= concurrent)
            {
                throw new ConflictException(strings[ProcessInstanceResources.StartLimitReached]);
            }
        }

        private int ReadCap(string setting, int fallback)
        {
            return int.TryParse(dynamicEnvironment?.AppSettings(setting), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var value) && value > 0
                ? value
                : fallback;
        }

        private async Task<bool> ReEntrantAsync(string definitionKey, CancellationToken token)
        {
            return await new ProcessHookRepository(dbContext, tenantRegistryId, userName)
                       .ExistsByDefinitionKeyReEntrantAsync(definitionKey, token).ConfigureAwait(false)
                   || await new ProcessBindingRepository(dbContext, tenantRegistryId, userName)
                       .ExistsByDefinitionKeyReEntrantAsync(definitionKey, token).ConfigureAwait(false);
        }

        private async Task<(Data.Poco.ProcessInstance Row, Data.Poco.ProcessDefinitionVersion Version)>
            RequireVisibleAsync(long instanceId, CancellationToken token)
        {
            var row = await new ProcessInstanceRepository(dbContext, tenantRegistryId).GetByIdAsync(instanceId, token)
                .ConfigureAwait(false);

            var version = row is null
                ? null
                : await new ProcessDefinitionVersionRepository(dbContext, userName)
                    .GetByIdAsync(row.DefinitionVersionId, token).ConfigureAwait(false);

            if (row is null || version is null
                            || !permissionValidation.HoldsAll(
                                ProcessDefinitionMapper.ToIntList(version.RequiredPermissionsJson)))
            {
                throw new NotFoundException(strings[ProcessInstanceResources.InstanceNotFound]);
            }

            return (row, version);
        }

        private async Task<Dictionary<string, ProcessInstanceSummary>> StatesAsync(
            List<Data.Poco.ProcessInstance> rows, string? businessKey, string? definitionKey, CancellationToken token)
        {
            if (rows.Count == 0)
            {
                return [];
            }

            try
            {
                var found = await engine.FindInstancesAsync(tenantMapper.ToEngineTenantId(tenantRegistryId),
                    string.IsNullOrWhiteSpace(businessKey) ? null : businessKey.Trim(),
                    string.IsNullOrWhiteSpace(definitionKey) ? null : definitionKey.Trim(), MaximumListed * 3,
                    token).ConfigureAwait(false);

                return found.GroupBy(f => f.Id).ToDictionary(g => g.Key, g => g.First());
            }
            catch (ProcessEngineException ex)
            {
                log.Warn($"ProcessInstance.List: the engine could not be asked for state ({ex.GetType().Name}).");

                return [];
            }
        }

        private async Task AddStartFormVariablesAsync(
            string definitionKey, string businessKey, CaseWorkflowFormEntryDto entry,
            Func<CaseWorkflowFormEntryDto, Task<CaseWorkflowFormEntryDto>>? submit, string dedupKey,
            Dictionary<string, object?> variables, CancellationToken token)
        {
            var definition = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                .GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, definitionKey, token).ConfigureAwait(false);

            var version = definition is null
                ? null
                : await new ProcessDefinitionVersionRepository(dbContext, userName)
                    .GetLastApprovedByProcessDefinitionIdAsync(definition.Id, token).ConfigureAwait(false);

            var declaration = version is null ? null : ProcessStartForm.Of($"version:{version.Id}", version.Content);

            if (declaration is null)
            {
                throw Invalid("StartForm", ProcessInstanceResources.StartFormNotTaken, "StartFormNotTaken");
            }

            if (!int.TryParse(businessKey, NumberStyles.None, CultureInfo.InvariantCulture, out var caseId)
                || entry.CaseId != caseId)
            {
                throw Invalid("StartForm", ProcessInstanceResources.StartFormWrongCase, "StartFormWrongCase");
            }

            var formGuid = (await new CaseWorkflowFormRepository(dbContext, tenantRegistryId)
                .GetByIdAsync(entry.CaseWorkflowFormId, token).ConfigureAwait(false))?.Guid;

            if (formGuid != declaration.FormGuid)
            {
                throw Invalid("StartForm", ProcessInstanceResources.StartFormMismatch, "StartFormMismatch");
            }

            if (submit is null)
            {
                throw Invalid("StartForm", ProcessInstanceResources.StartFormNotSubmittable, "StartFormNotSubmittable");
            }

            if (await new ProcessInstanceRepository(dbContext, tenantRegistryId)
                    .GetByDedupKeyAsync(dedupKey, token).ConfigureAwait(false) is null)
            {
                await submit(entry).ConfigureAwait(false);
            }

            foreach (var (name, value) in ProcessFormVariables.CollectValues(declaration.Mappings, entry.Payload, log))
            {
                variables[name] = value;
            }

            if (variables.Count > ProcessEventCatalogue.MaximumVariables)
            {
                throw Invalid("Variables", ProcessInstanceResources.VariablesMaxCount, "VariablesMaximumCount",
                    ProcessEventCatalogue.MaximumVariables);
            }
        }

        private Dictionary<string, object?> ValidateVariables(Dictionary<string, string> supplied,
            bool businessKeyIsCase)
        {
            if (supplied.Count > ProcessEventCatalogue.MaximumVariables)
            {
                throw Invalid("Variables", ProcessInstanceResources.VariablesMaxCount, "VariablesMaximumCount",
                    ProcessEventCatalogue.MaximumVariables);
            }

            var result = new Dictionary<string, object?>(StringComparer.Ordinal);

            foreach (var (name, value) in supplied)
            {
                if (!VariableName().IsMatch(name) || name.StartsWith("jube", StringComparison.OrdinalIgnoreCase)
                                                  || (!businessKeyIsCase && string.Equals(name, "caseId",
                                                      StringComparison.OrdinalIgnoreCase)))
                {
                    throw Invalid("Variables", ProcessInstanceResources.VariableNameNotAllowed,
                        "VariableNameNotAllowed");
                }

                if ((value ?? string.Empty).Length > MaximumVariableValueCharacters)
                {
                    throw Invalid("Variables", ProcessInstanceResources.VariableValueMaxLength,
                        "VariableValueMaximumLength", name, MaximumVariableValueCharacters);
                }

                result[name] = value ?? string.Empty;
            }

            return result;
        }

        private async Task<T> RunAsync<T>(string operation, int[] required, Func<OperationScope, Task<T>> action)
        {
            using var op = OperationScope.Start("ProcessInstance", operation, userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted($"ProcessInstance.{operation}", required);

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
                log.Error($"ProcessInstance.{operation}: unexpected failure user={userName}", ex);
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

            throw new ForbiddenException(strings[ProcessInstanceResources.PermissionDenied], required);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"ProcessInstance: validation failed user={userName} props=[{propertyName}] code={errorCode}");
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