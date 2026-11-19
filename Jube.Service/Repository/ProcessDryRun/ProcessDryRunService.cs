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
using Jube.Dto.Repository.ProcessDryRun;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Process.DryRun;
using Jube.Service.Process.DryRun.Models;
using Jube.Service.Process.Tools;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Security;
using log4net;

namespace Jube.Service.Repository.ProcessDryRun
{
    public sealed class ProcessDryRunService
    {
        private static readonly int[] permissions = [ProcessDefinitionService.AuthorPermission];

        private readonly IProcessDefinitionGuard guard;
        private readonly PermissionValidation permissionValidation;
        private readonly int tenantRegistryId;
        private readonly ProcessDryRunner runner;

        private ProcessDryRunService(
            PermissionValidation permissionValidation, int tenantRegistryId, IProcessDefinitionGuard guard,
            IProcessToolCatalogue tools)
        {
            this.permissionValidation = permissionValidation;
            this.tenantRegistryId = tenantRegistryId;
            this.guard = guard;
            runner = new ProcessDryRunner(tools);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static async Task<ProcessDryRunService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, IProcessDefinitionGuard guard,
            IProcessToolCatalogue? tools = null, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false) ?? throw new NotAuthenticatedException("The request is not authenticated.");

            return new ProcessDryRunService(
                await PermissionValidation.CreateAsync(dbContext, userName, log, token).ConfigureAwait(false), tenant,
                guard, tools ?? ProcessToolRegistry.Default);
        }

        public Task<ProcessDryRunResultDto> RunAsync(ProcessDryRunRequestDto request, CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();

            if (!permissionValidation.ActiveUser || !permissionValidation.Validate(permissions))
            {
                throw new ForbiddenException("The permission needed for this is not held.", permissions);
            }

            var input = new ProcessDryRunInput(ProcessDryRunRequests.Variables(request.Variables),
                ProcessDryRunRequests.Choices(request.Choices), ProcessDryRunRequests.Results(request.Results),
                ProcessDryRunRequests.Failing(request.FailingSteps));

            var inspected = ProcessDryRunRequests.Inspect(guard, tenantRegistryId, request.Content);
            var findings = ProcessDryRunRequests.Findings(inspected);

            if (!inspected.IsAccepted)
            {
                return Task.FromResult(new ProcessDryRunResultDto(false, findings, false, null, null, null, [], [], [],
                    [], [], []));
            }

            return Task.FromResult(ProcessDryRunRequests.ToDto(runner.Run(request.Content, input), findings));
        }
    }
}
