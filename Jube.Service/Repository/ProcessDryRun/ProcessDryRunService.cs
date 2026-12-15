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
using Jube.Data.Context;
using Jube.Data.Repository;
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
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ProcessDryRun
{
    public sealed class ProcessDryRunService
    {
        private static readonly int[] permissions = [ProcessDefinitionService.AuthorPermission];

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly IProcessDefinitionGuard guard;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly ProcessDryRunner runner;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessDryRunService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation,
            IProcessDefinitionGuard guard, IProcessToolCatalogue tools, ILog log, ILog auditLog,
            IServiceChangeBus serviceChangeBus, IStringLocalizer strings)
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
            runner = new ProcessDryRunner(tools);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<ProcessDryRunService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IProcessDefinitionGuard guard, IProcessToolCatalogue? tools,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, guard, tools,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessDryRunService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IProcessDefinitionGuard guard, IProcessToolCatalogue? tools, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessDryRunResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessDryRun.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessDryRunResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessDryRun.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessDryRunResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessDryRunService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                guard,
                tools ?? ProcessToolRegistry.Default, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Runs a process document in simulation, with the variables, choices and results given, " +
                     "and reports the path it takes and the guard findings, without starting an instance, " +
                     "calling a tool or changing anything.")]
        [ServiceOperation("ProcessDryRunRun", OperationKind.Read, Idempotent = true)]
        public Task<ProcessDryRunResultDto> RunAsync(
            [Description(
                "The simulation: the BPMN content, the starting variables, the choices to take at gateways, the results to return from steps and the steps to fail.")]
            ProcessDryRunRequestDto request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ProcessDryRun", "Run", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("ProcessDryRun.Run");

                token.ThrowIfCancellationRequested();

                var input = new ProcessDryRunInput(ProcessDryRunRequests.Variables(strings, request.Variables),
                    ProcessDryRunRequests.Choices(strings, request.Choices),
                    ProcessDryRunRequests.Results(strings, request.Results),
                    ProcessDryRunRequests.Failing(strings, request.FailingSteps));

                var inspected = ProcessDryRunRequests.Inspect(guard, tenantRegistryId, request.Content);
                var findings = ProcessDryRunRequests.Findings(inspected);

                if (!inspected.IsAccepted)
                {
                    return Task.FromResult(new ProcessDryRunResultDto(false, findings, false, null, null, null, [], [],
                        [], [], [], []));
                }

                return Task.FromResult(ProcessDryRunRequests.ToDto(runner.Run(request.Content, input), findings));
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
                log.Error($"ProcessDryRun.Run: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Runs a stored version of a process in simulation, with the variables, choices and results " +
                     "given, and reports the path it takes and the guard findings, without starting an instance, " +
                     "calling a tool or changing anything. No document is sent.")]
        [ServiceOperation("ProcessDryRunRunVersion", OperationKind.Read, Idempotent = true)]
        public async Task<ProcessDryRunResultDto> RunVersionAsync(
            [Description("Numeric identifier of the version, from ProcessDefinitionListVersions.")]
            int versionId,
            [Description(
                "The simulation: the starting variables, the choices to take at gateways, the results to return from steps and the steps to fail.")]
            ProcessDryRunVersionRequestDto request,
            CancellationToken token = default)
        {
            EnsurePermitted("ProcessDryRun.RunVersion");

            var content = await StoredProcessDocument
                .LoadAsync(dbContext, tenantRegistryId, userName, versionId, strings, token).ConfigureAwait(false);

            return await RunAsync(new ProcessDryRunRequestDto(content, request.Variables, request.Choices,
                request.Results, request.FailingSteps), token).ConfigureAwait(false);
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

            throw new ForbiddenException(strings[ProcessDryRunResources.PermissionDenied], permissions);
        }
    }
}