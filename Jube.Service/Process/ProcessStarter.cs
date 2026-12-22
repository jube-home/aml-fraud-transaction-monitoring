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

using Jube.BackgroundJobs;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Process.Models;
using Jube.Service.Repository.ProcessDefinition;

namespace Jube.Service.Process
{
    public sealed class ProcessStarter(
        DbContext dbContext,
        int tenantRegistryId,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        ProcessChangeAnnouncer? announcer = null)
    {
        private readonly ProcessDefinitionRepository definitions = new(dbContext, tenantRegistryId, "process-starter");
        private readonly ProcessInstanceRepository instances = new(dbContext, tenantRegistryId);
        private readonly ProcessDefinitionVersionRepository versions = new(dbContext, "process-starter");

        public async Task<StartedProcess> StartAsync(StartProcessCommand command, CancellationToken token = default)
        {
            var definition = await definitions.GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, command.DefinitionKey,
                token).ConfigureAwait(false);

            if (definition is null)
            {
                throw new NotFoundException($"There is no process with the key '{command.DefinitionKey}'.");
            }

            var version = await versions.GetLastApprovedByProcessDefinitionIdAsync(definition.Id, token)
                .ConfigureAwait(false);

            if (version is null)
            {
                throw new ConflictException(
                    $"The process '{command.DefinitionKey}' has no approved version, so it cannot be started.");
            }

            var required = ProcessDefinitionMapper.ToIntList(version.RequiredPermissionsJson);

            if (command.CallerHoldsAll is not null && !command.CallerHoldsAll(required))
            {
                throw new ForbiddenException(
                    $"Starting '{command.DefinitionKey}' needs permissions that are not held.", [.. required]);
            }

            var startedUser = command.StartedUser ?? version.RunAsUser ?? "system";
            var existing = await instances.GetByDedupKeyAsync(command.DedupKey, token).ConfigureAwait(false);
            var row = existing;

            if (existing is null)
            {
                row = await instances.TryInsertAsync(new ProcessInstance
                {
                    DefinitionKey = command.DefinitionKey,
                    DefinitionVersionId = version.Id,
                    BusinessKey = command.BusinessKey,
                    DedupKey = command.DedupKey,
                    StartedUser = startedUser,
                    RunAsUser = version.RunAsUser,
                    HookId = command.HookId,
                    OutboxId = command.OutboxId,
                    StartedVia = command.StartedVia
                }, token).ConfigureAwait(false);

                if (row is null)
                {
                    existing = await instances.GetByDedupKeyAsync(command.DedupKey, token).ConfigureAwait(false);

                    return Describe(existing!, true);
                }
            }
            else if (existing.EngineInstanceId is not null)
            {
                return Describe(existing, true);
            }

            var engineTenant = tenantMapper.ToEngineTenantId(tenantRegistryId);

            try
            {
                var engineInstanceId = existing is null
                    ? null
                    : await ProcessEngineInstanceFinder.FindAsync(engine, engineTenant, existing, token)
                        .ConfigureAwait(false);

                if (engineInstanceId is null)
                {
                    var variables = ProcessEventVariables.ToProcessVariables(command.Variables).ToDictionary(
                        pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

                    variables["jubeInitiator"] = ProcessVariable.Text(startedUser);
                    variables["jubeRunAs"] = version.RunAsUser is null
                        ? ProcessVariable.Empty
                        : ProcessVariable.Text(version.RunAsUser);
                    variables["jubeDefinitionVersion"] = ProcessVariable.Integer(version.VersionNumber);
                    variables[ProcessEngineInstanceFinder.IdentityVariable] =
                        ProcessVariable.Text(row!.Guid.ToString());

                    var started = await engine.StartAsync(
                        new StartProcessRequest(engineTenant, command.DefinitionKey, command.BusinessKey, variables),
                        token).ConfigureAwait(false);

                    engineInstanceId = started.Id;
                }

                await instances.SetEngineInstanceIdAsync(row!.Id, engineInstanceId, token).ConfigureAwait(false);
                row.EngineInstanceId = engineInstanceId;

                ProcessMetrics.InstanceStarted();
                JobWakeSignal.Signal(JobWakeNames.ProcessWorker);
                announcer?.AnnounceProcess(tenantRegistryId, ProcessChangeAnnouncer.CaseOf(command.BusinessKey));

                return Describe(row, false);
            }
            catch (Exception ex)
            {
                if (existing is null && ex is not ProcessEngineUnavailableException)
                {
                    await instances.AbandonUnconfirmedAsync(row!.Id, "The process engine did not start the instance.",
                        CancellationToken.None).ConfigureAwait(false);
                }

                throw;
            }
        }

        public static string ManualDedupKey(string startedUser, Guid requestId)
        {
            return $"manual:{startedUser.ToLowerInvariant()}:{requestId:N}";
        }

        private static StartedProcess Describe(ProcessInstance row, bool already)
        {
            return new StartedProcess(row.Id, row.EngineInstanceId, row.DefinitionKey, row.DefinitionVersionId,
                row.BusinessKey, already);
        }
    }
}