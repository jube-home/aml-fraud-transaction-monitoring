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

using System.Text;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Models;
using log4net;
using Jube.Data.Query.GetApprovedProcessDefinitionVersionsAllTenantsQuery;

namespace Jube.Service.Process
{
    public sealed class ProcessCatalogueReconciler(
        DbContext dbContext,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        IProcessDefinitionGuard guard,
        ILog log)
    {
        public const string HashMismatchReason = "The stored document no longer matches the hash recorded at upload.";
        public const string GuardRefusalReasonPrefix = "The document no longer passes deployment guard version";

        public async Task<ProcessReconcileResult> ReconcileOnceAsync(CancellationToken token = default)
        {
            var versions = new ProcessDefinitionVersionRepository(dbContext, "ProcessReconciler");
            var rows = await new GetApprovedProcessDefinitionVersionsAllTenantsQuery(dbContext).ExecuteAsync(token)
                .ConfigureAwait(false);
            int redeployed = 0, suspended = 0, failed = 0;

            foreach (var (definition, version) in rows)
            {
                token.ThrowIfCancellationRequested();

                try
                {
                    var inspected = guard.Inspect(new ProcessDefinitionSubmission(
                        definition.TenantRegistryId, (ProcessDefinitionKind)definition.KindId, definition.Name,
                        Encoding.UTF8.GetBytes(version.Content)));

                    if (!inspected.IsAccepted || inspected.Definition is null
                                              || !string.Equals(inspected.Definition.ContentHash, version.ContentHash,
                                                  StringComparison.Ordinal))
                    {
                        var codes = string.Join(", ", inspected.Findings.Select(f => f.Code).Distinct());
                        var reason = inspected.IsAccepted
                            ? HashMismatchReason
                            : $"{GuardRefusalReasonPrefix} {guard.Version} ({codes}).";

                        version.StatusId = (byte)ProcessDefinitionVersionStatus.Suspended;
                        version.DecisionReason = reason;
                        await versions.UpdateAsync(version, token).ConfigureAwait(false);

                        await SuspendInEngineAsync(definition, token).ConfigureAwait(false);

                        suspended++;
                        log.Warn($"ProcessCatalogue: definition {definition.DefinitionKey} version " +
                                 $"{version.VersionNumber} of tenant {definition.TenantRegistryId} was suspended: {reason}");

                        continue;
                    }

                    var engineTenant = tenantMapper.ToEngineTenantId(definition.TenantRegistryId);

                    var deployed = await engine.ListDefinitionsAsync(engineTenant, inspected.Definition.DefinitionKey,
                        token).ConfigureAwait(false);

                    var present = deployed.Any(d => !d.Suspended && d.Key == inspected.Definition.DefinitionKey
                                                                 && d.DefinitionId == version.EngineDefinitionId);

                    var current = version.GuardVersion == guard.Version;

                    if (!present)
                    {
                        var result = await engine.DeployAsync(inspected.Definition, token).ConfigureAwait(false);

                        version.DeploymentId = result.DeploymentId;
                        version.EngineDefinitionId =
                            result.Definitions.Count > 0 ? result.Definitions[0].DefinitionId : null;
                        version.DeployedDate = DateTime.UtcNow;
                        version.GuardVersion = guard.Version;
                        await versions.UpdateAsync(version, token).ConfigureAwait(false);

                        redeployed++;
                        log.Info($"ProcessCatalogue: definition {definition.DefinitionKey} version " +
                                 $"{version.VersionNumber} of tenant {definition.TenantRegistryId} was redeployed.");
                    }
                    else if (!current)
                    {
                        version.GuardVersion = guard.Version;
                        await versions.UpdateAsync(version, token).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    failed++;
                    log.Warn($"ProcessCatalogue: definition {definition.DefinitionKey} of tenant " +
                             $"{definition.TenantRegistryId} could not be reconciled ({ex.GetType().Name}).");
                }
            }

            return new ProcessReconcileResult(rows.Count, redeployed, suspended, failed);
        }

        private async Task SuspendInEngineAsync(ProcessDefinition definition, CancellationToken token)
        {
            try
            {
                await engine.SuspendDefinitionAsync(tenantMapper.ToEngineTenantId(definition.TenantRegistryId),
                    definition.DefinitionKey, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"ProcessCatalogue: the engine copy of {definition.DefinitionKey} could not be suspended " +
                         $"({ex.GetType().Name}); Jube will refuse to start it regardless.");
            }
        }
    }
}