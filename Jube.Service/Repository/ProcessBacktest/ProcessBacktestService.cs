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

using Jube.Service.Agent.Models;
using System.ComponentModel;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Query.GetProcessBacktestCaseSampleQuery;
using Jube.Data.Query.GetProcessBacktestScopesQuery;
using Jube.Data.Repository;
using Jube.Dto.Repository.ProcessBacktest;
using Jube.Dto.Repository.ProcessDryRun;
using Jube.Process.Abstractions.Interfaces;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Process.DryRun;
using Jube.Service.Process.DryRun.Models;
using Jube.Service.Process.Tools;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Repository.ProcessDryRun;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ProcessBacktest
{
    public sealed class ProcessBacktestService
    {
        public const int MaximumStoppedCases = 50;
        public const int MaximumWeights = 100;

        private static readonly int[] permissions = [ProcessDefinitionService.AuthorPermission];

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly IStringLocalizer dryRunStrings;
        private readonly IProcessDefinitionGuard guard;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly ProcessDryRunner runner;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessBacktestService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, IProcessDefinitionGuard guard, IProcessToolCatalogue tools,
            ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus, IStringLocalizer strings,
            IStringLocalizer dryRunStrings)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.guard = guard;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.dryRunStrings = dryRunStrings;
            runner = new ProcessDryRunner(tools);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<ProcessBacktestService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IProcessDefinitionGuard guard, IProcessToolCatalogue? tools,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, guard, tools,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessBacktestService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IProcessDefinitionGuard guard, IProcessToolCatalogue? tools, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessBacktestResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessBacktest.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessBacktestResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessBacktest.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessBacktestResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessBacktestService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                guard, tools ?? ProcessToolRegistry.Default, log, auditLog, serviceChangeBus, strings,
                stringLocalizerFactory.Create(typeof(ProcessDryRunResources)));
        }

        [Description("Lists the case workflows a process backtest may sample cases from.")]
        [ServiceOperation("ProcessBacktestListScopes", OperationKind.Read, Idempotent = true)]
        public async Task<List<ProcessBacktestWorkflowDto>> ScopesAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("ProcessBacktest", "Scopes", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("ProcessBacktest.Scopes");

                var role = await RoleAsync(token).ConfigureAwait(false);

                var rows = await new GetProcessBacktestScopesQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(role, token).ConfigureAwait(false);

                return
                [
                    .. rows.GroupBy(r => r.WorkflowGuid).Select(g => new ProcessBacktestWorkflowDto(g.Key,
                        g.First().WorkflowName,
                        [
                            .. g.GroupBy(s => s.StatusGuid)
                                .Select(s => new ProcessBacktestStatusDto(s.Key, s.First().StatusName))
                        ]))
                ];
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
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
                log.Error($"ProcessBacktest.Scopes: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Replays a process document over a sample of existing cases and reports the paths it " +
                     "would have taken and how often, without starting an instance or changing a case.")]
        [ServiceOperation("ProcessBacktestRun", OperationKind.Read, Idempotent = true)]
        public async Task<ProcessBacktestResultDto> RunAsync(
            [Description(
                "The backtest: the BPMN content, the case workflow, the sample size, an optional date range, the starting variables and the branch weights.")]
            ProcessBacktestRequestDto request, CancellationToken token = default)
        {
            using var op = OperationScope.Start("ProcessBacktest", "Run", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("ProcessBacktest.Run");

                if (request.SampleSize is < 1 or > GetProcessBacktestCaseSampleQuery.MaximumSample)
                {
                    throw Invalid("SampleSize", ProcessBacktestResources.SampleSizeRange, "SampleSizeRange",
                        GetProcessBacktestCaseSampleQuery.MaximumSample);
                }

                if (request.From is not null && request.To is not null && request.From > request.To)
                {
                    throw Invalid("From", ProcessBacktestResources.DateRangeInvalid, "DateRangeInvalid");
                }

                if ((request.Weights?.Count ?? 0) > MaximumWeights
                    || request.Weights?.Any(w => w.Weight is < 0 or > 1_000_000 ||
                                                 string.IsNullOrWhiteSpace(w.ElementId)
                                                 || w.ElementId.Length > ProcessDryRunRequests.MaximumKeyCharacters
                                                 || (w.Key?.Length ?? 0) >
                                                 ProcessDryRunRequests.MaximumKeyCharacters) == true)
                {
                    throw Invalid("Weights", ProcessBacktestResources.WeightsInvalid, "WeightsInvalid");
                }

                var fixedVariables = ProcessDryRunRequests.Variables(dryRunStrings, request.Variables);
                var inspected = ProcessDryRunRequests.Inspect(guard, tenantRegistryId, request.Content);
                var findings = ProcessDryRunRequests.Findings(inspected);

                var plan = inspected.IsAccepted ? ProcessDryRunner.Plan(request.Content) : null;

                if (plan is null)
                {
                    return new ProcessBacktestResultDto(false, findings, 0, 0, 0, [], [], [], []);
                }

                var role = await RoleAsync(token).ConfigureAwait(false);

                var sample = await new GetProcessBacktestCaseSampleQuery(dbContext, tenantRegistryId).ExecuteAsync(role,
                    request.CaseWorkflowGuid, request.CaseWorkflowStatusGuid, request.From, request.To,
                    request.SampleSize,
                    token).ConfigureAwait(false);

                var weights = (request.Weights ?? [])
                    .Where(w => w.Weight > 0)
                    .GroupBy(w => w.ElementId, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.Select(w => (w.Key ?? string.Empty, w.Weight)).ToList(),
                        StringComparer.Ordinal);

                var outcomes = new Dictionary<string, int>(StringComparer.Ordinal);
                var branches = plan.Model.Flows.ToDictionary(f => f.Id, _ => 0, StringComparer.Ordinal);
                var reached = new HashSet<string>(StringComparer.Ordinal);
                var stopped = new List<ProcessBacktestStoppedDto>();
                var completed = 0;
                var stoppedCount = 0;

                foreach (var row in sample)
                {
                    token.ThrowIfCancellationRequested();

                    var variables = new Dictionary<string, object?>(fixedVariables, StringComparer.Ordinal)
                    {
                        ["caseId"] = (long)row.Id,
                        ["caseWorkflowId"] = (long)row.WorkflowId,
                        ["caseKeyValue"] = row.CaseKeyValue,
                        ["priority"] = row.Priority is null ? null : (long)row.Priority.Value,
                        ["status"] = row.StatusName,
                        ["statusGuid"] = row.StatusGuid.ToString()
                    };

                    var choices = weights.ToDictionary(w => w.Key, w => Pick(w.Value, row.Id), StringComparer.Ordinal);

                    var result = runner.Run(plan,
                        new ProcessDryRunInput(variables, choices, new Dictionary<string, string>(),
                            new HashSet<string>()));

                    foreach (var step in result.Steps)
                    {
                        reached.Add(step.ElementId);
                    }

                    foreach (var flow in result.FlowsTaken)
                    {
                        branches[flow]++;
                    }

                    if (result.Completed)
                    {
                        completed++;

                        var key = result.OutcomeElementId ?? string.Empty;

                        outcomes[key] = outcomes.GetValueOrDefault(key) + 1;

                        continue;
                    }

                    stoppedCount++;

                    if (stopped.Count < MaximumStoppedCases)
                    {
                        stopped.Add(new ProcessBacktestStoppedDto(row.Id, row.CaseKeyValue, result.Problem?.ElementId,
                            result.Problem?.Code ?? string.Empty, result.Problem?.Message ?? string.Empty));
                    }
                }

                var labels = plan.Model.Nodes.ToDictionary(n => n.Id, n => n.Label, StringComparer.Ordinal);
                var fan = plan.Model.Flows.GroupBy(f => f.Source).Where(g => g.Count() > 1).Select(g => g.Key)
                    .ToHashSet(StringComparer.Ordinal);

                return new ProcessBacktestResultDto(true, findings, sample.Count, completed, stoppedCount,
                    [
                        .. outcomes.OrderByDescending(o => o.Value).ThenBy(o => o.Key, StringComparer.Ordinal)
                            .Select(o =>
                                new ProcessBacktestCountDto(o.Key,
                                    o.Key.Length == 0 ? string.Empty : labels.GetValueOrDefault(o.Key, o.Key),
                                    o.Value))
                    ],
                    [
                        .. plan.Model.Flows.Where(f => fan.Contains(f.Source)).Select(f =>
                            new ProcessBacktestBranchDto(f.Id,
                                f.Label, f.Source, labels.GetValueOrDefault(f.Source, f.Source), branches[f.Id]))
                    ],
                    sample.Count == 0
                        ? []
                        :
                        [
                            .. plan.Model.Nodes.Where(n => !reached.Contains(n.Id))
                                .Select(n => new ProcessDryRunUnreachedDto(n.Id, n.Label))
                        ],
                    stopped);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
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
                log.Error($"ProcessBacktest.Run: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Replays a stored version of a process over a sample of existing cases and reports the paths " +
                     "it would have taken and how often, without starting an instance or changing a case. No " +
                     "document is sent.")]
        [ServiceOperation("ProcessBacktestRunVersion", OperationKind.Read, Idempotent = true)]
        public async Task<ProcessBacktestResultDto> RunVersionAsync(
            [Description("Numeric identifier of the version, from ProcessDefinitionListVersions.")]
            int versionId,
            [Description(
                "The backtest: the case workflow, the sample size, an optional date range, the starting variables and the branch weights.")]
            ProcessBacktestVersionRequestDto request,
            CancellationToken token = default)
        {
            EnsurePermitted("ProcessBacktest.RunVersion");

            var content = await StoredProcessDocument
                .LoadAsync(dbContext, tenantRegistryId, userName, versionId, dryRunStrings, token)
                .ConfigureAwait(false);

            return await RunAsync(new ProcessBacktestRequestDto(content, request.CaseWorkflowGuid,
                    request.CaseWorkflowStatusGuid, request.SampleSize, request.From, request.To, request.Variables,
                    request.Weights), token)
                .ConfigureAwait(false);
        }

        private static string Pick(IReadOnlyList<(string Key, int Weight)> options, int caseId)
        {
            var total = options.Sum(o => (long)o.Weight);
            var slot = (long)((ulong)caseId * 2654435761UL % (ulong)total);

            foreach (var option in options)
            {
                if (slot < option.Weight)
                {
                    return option.Key;
                }

                slot -= option.Weight;
            }

            return options[^1].Key;
        }

        private async Task<Guid> RoleAsync(CancellationToken token)
        {
            var user = await new UserRegistryRepository(dbContext, tenantRegistryId)
                .GetByUserNameAsync(userName, token).ConfigureAwait(false);

            return user?.RoleRegistryGuid ?? Guid.Empty;
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[ProcessBacktestResources.PermissionDenied], permissions);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"ProcessBacktest: validation failed user={userName} props=[{propertyName}] code={errorCode}");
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