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
using Jube.Data.Query.GetProcessBacktestCaseSampleQuery;
using Jube.Data.Query.GetProcessBacktestScopesQuery;
using Jube.Data.Repository;
using Jube.Dto.Repository.ProcessBacktest;
using Jube.Dto.Repository.ProcessDryRun;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Process.DryRun;
using Jube.Service.Process.DryRun.Models;
using Jube.Service.Process.Tools;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;

namespace Jube.Service.Repository.ProcessBacktest
{
    public sealed class ProcessBacktestService
    {
        public const int MaximumStoppedCases = 50;
        public const int MaximumWeights = 100;

        private static readonly int[] permissions = [ProcessDefinitionService.AuthorPermission];

        private readonly DbContext dbContext;
        private readonly IProcessDefinitionGuard guard;
        private readonly PermissionValidation permissionValidation;
        private readonly ProcessDryRunner runner;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessBacktestService(
            DbContext dbContext, string userName, int tenantRegistryId, PermissionValidation permissionValidation,
            IProcessDefinitionGuard guard, IProcessToolCatalogue tools)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.guard = guard;
            runner = new ProcessDryRunner(tools);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static async Task<ProcessBacktestService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IProcessDefinitionGuard guard,
            IProcessToolCatalogue? tools = null, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false) ?? throw new NotAuthenticatedException("The request is not authenticated.");

            return new ProcessBacktestService(dbContext, userName, tenant,
                await PermissionValidation.CreateAsync(dbContext, userName, log, token).ConfigureAwait(false), guard,
                tools ?? ProcessToolRegistry.Default);
        }

        public async Task<List<ProcessBacktestWorkflowDto>> ScopesAsync(CancellationToken token = default)
        {
            Require();

            var role = await RoleAsync(token).ConfigureAwait(false);

            var rows = await new GetProcessBacktestScopesQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(role, token).ConfigureAwait(false);

            return [.. rows.GroupBy(r => r.WorkflowGuid).Select(g => new ProcessBacktestWorkflowDto(g.Key,
                g.First().WorkflowName,
                [.. g.GroupBy(s => s.StatusGuid).Select(s => new ProcessBacktestStatusDto(s.Key, s.First().StatusName))]))];
        }

        public async Task<ProcessBacktestResultDto> RunAsync(
            ProcessBacktestRequestDto request, CancellationToken token = default)
        {
            Require();

            if (request.SampleSize is < 1 or > GetProcessBacktestCaseSampleQuery.MaximumSample)
            {
                throw new ValidationException(
                    $"The sample size must be between 1 and {GetProcessBacktestCaseSampleQuery.MaximumSample}.");
            }

            if (request.From is not null && request.To is not null && request.From > request.To)
            {
                throw new ValidationException("The start of the date range must not be after its end.");
            }

            if ((request.Weights?.Count ?? 0) > MaximumWeights
                || request.Weights?.Any(w => w.Weight is < 0 or > 1_000_000 || string.IsNullOrWhiteSpace(w.ElementId)
                                             || w.ElementId.Length > ProcessDryRunRequests.MaximumKeyCharacters
                                             || (w.Key?.Length ?? 0) > ProcessDryRunRequests.MaximumKeyCharacters) == true)
            {
                throw new ValidationException("The choice weights are not valid.");
            }

            var fixedVariables = ProcessDryRunRequests.Variables(request.Variables);
            var inspected = ProcessDryRunRequests.Inspect(guard, tenantRegistryId, request.Content);
            var findings = ProcessDryRunRequests.Findings(inspected);

            var plan = inspected.IsAccepted ? ProcessDryRunner.Plan(request.Content) : null;

            if (plan is null)
            {
                return new ProcessBacktestResultDto(false, findings, 0, 0, 0, [], [], [], []);
            }

            var role = await RoleAsync(token).ConfigureAwait(false);

            var sample = await new GetProcessBacktestCaseSampleQuery(dbContext, tenantRegistryId).ExecuteAsync(role,
                request.CaseWorkflowGuid, request.CaseWorkflowStatusGuid, request.From, request.To, request.SampleSize,
                token).ConfigureAwait(false);

            var weights = (request.Weights ?? [])
                .Where(w => w.Weight > 0)
                .GroupBy(w => w.ElementId, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(w => (w.Key, w.Weight)).ToList(), StringComparer.Ordinal);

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
                    new ProcessDryRunInput(variables, choices, new Dictionary<string, string>(), new HashSet<string>()));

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
                [.. outcomes.OrderByDescending(o => o.Value).ThenBy(o => o.Key, StringComparer.Ordinal).Select(o =>
                    new ProcessBacktestCountDto(o.Key, o.Key.Length == 0 ? string.Empty : labels.GetValueOrDefault(o.Key, o.Key),
                        o.Value))],
                [.. plan.Model.Flows.Where(f => fan.Contains(f.Source)).Select(f => new ProcessBacktestBranchDto(f.Id,
                    f.Label, f.Source, labels.GetValueOrDefault(f.Source, f.Source), branches[f.Id]))],
                sample.Count == 0
                    ? []
                    : [.. plan.Model.Nodes.Where(n => !reached.Contains(n.Id))
                        .Select(n => new ProcessDryRunUnreachedDto(n.Id, n.Label))],
                stopped);
        }

        private static string Pick(IReadOnlyList<(string Key, int Weight)> options, int caseId)
        {
            var total = options.Sum(o => (long)o.Weight);
            var slot = (long)(((ulong)caseId * 2654435761UL) % (ulong)total);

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

        private void Require()
        {
            if (!permissionValidation.ActiveUser || !permissionValidation.Validate(permissions))
            {
                throw new ForbiddenException("The permission needed for this is not held.", permissions);
            }
        }

        private async Task<Guid> RoleAsync(CancellationToken token)
        {
            var role = await dbContext.UserRegistry
                .Where(w => w.Name == userName && (w.Deleted == 0 || w.Deleted == null))
                .Select(s => s.RoleRegistryGuid).FirstOrDefaultAsync(token).ConfigureAwait(false);

            return role;
        }
    }
}
