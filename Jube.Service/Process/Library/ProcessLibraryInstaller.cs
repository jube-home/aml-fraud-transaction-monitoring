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
using Jube.Data.Query.GetSeedAnchorsQuery;
using Jube.Data.Query.Models;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Library.Models;
using Jube.Service.Repository.ProcessDefinition;
using log4net;

namespace Jube.Service.Process.Library
{
    public sealed class ProcessLibraryInstaller(DbContext dbContext, IProcessDefinitionGuard guard, ILog log)
    {
        public const string Installer = "Administrator";
        public const string InstalledReasonPrefix = "Installed by Jube.";

        private static readonly (CaseDecisionKind Kind, string Process)[] demonstrationBindings =
        [
            (CaseDecisionKind.Close, ProcessLibrary.DecisionReviewKey),
            (CaseDecisionKind.Reopen, ProcessLibrary.DecisionReviewKey),
            (CaseDecisionKind.HoldRelease, ProcessLibrary.DecisionReviewKey),
            (CaseDecisionKind.HoldRefuse, ProcessLibrary.DecisionReviewKey)
        ];

        public const string InformationReceivedMessage = "information-received";

        private static readonly (string Name, ProcessEventKind Event, string Process, ProcessHookMode Mode,
            string? Message, bool Enabled)[] demonstrationHooks =
            [
                ("Escalate on checklist breach", ProcessEventKind.CaseChecklistBreached,
                    ProcessLibrary.EscalateOnBreachKey, ProcessHookMode.Start, null, false),
                ("Triage new cases", ProcessEventKind.CaseCreated, ProcessLibrary.TriageNewCaseKey,
                    ProcessHookMode.Start, null, false),
                ("Information received", ProcessEventKind.CaseNoteAdded, ProcessLibrary.RequestInformationKey,
                    ProcessHookMode.Correlate, InformationReceivedMessage, true)
            ];

        public async Task<int> InstallAsync(CancellationToken token = default)
        {
            var tenants = (await new TenantRegistryRepository(dbContext, Installer).GetAsync(token)
                .ConfigureAwait(false)).Select(s => s.Id).ToList();

            var anchors = await new GetSeedAnchorsQuery(dbContext).ExecuteAsync(token).ConfigureAwait(false);
            var upgraded = 0;

            foreach (var tenant in tenants)
            {
                token.ThrowIfCancellationRequested();

                if (await new DefaultProvisionRepository(dbContext, tenant)
                        .GetByAreaAsync((short)DefaultArea.Process, token).ConfigureAwait(false) is null)
                {
                    continue;
                }

                upgraded += await UpgradeTenantAsync(tenant, anchors, token).ConfigureAwait(false);
            }

            return upgraded;
        }

        public async Task<int> UpgradeTenantAsync(int tenant, SeedAnchorsRow anchors, CancellationToken token = default)
        {
            var definitions = new ProcessDefinitionRepository(dbContext, tenant, Installer);
            var versions = new ProcessDefinitionVersionRepository(dbContext, Installer);
            var upgraded = 0;

            foreach (var template in await new DefaultProcessDefinitionRepository(dbContext).GetAsync(token)
                         .ConfigureAwait(false))
            {
                var existing = await definitions.GetByKeyAsync((byte)template.KindId, template.Key, token)
                    .ConfigureAwait(false);

                if (existing is null || existing.DefaultTemplateGuid != template.Guid)
                {
                    continue;
                }

                upgraded += await UpgradeAsync(existing, ToLibrary(template), versions, token).ConfigureAwait(false);
            }

            if (anchors.TenantRegistryId != tenant || anchors.CaseWorkflowId is null
                                                   || anchors.CaseWorkflowGuid is null)
            {
                return upgraded;
            }

            await BindDemonstrationAsync(tenant, anchors.EntityAnalysisModelGuid, anchors.CaseWorkflowId.Value,
                anchors.CaseWorkflowGuid.Value, token).ConfigureAwait(false);
            await InstallDraftsAsync(tenant, definitions, versions, token).ConfigureAwait(false);

            return upgraded;
        }

        private static ProcessLibraryDefinition ToLibrary(DefaultProcessDefinition template)
        {
            return new ProcessLibraryDefinition(template.Key, template.Name, template.Description, template.Content,
                (ProcessDefinitionKind)template.KindId, template.RunAsUser, template.ProcessTypeId);
        }

        public async Task<int> InstallTenantAsync(int tenant, CancellationToken token = default)
        {
            var anchors = await new GetSeedAnchorsQuery(dbContext).ExecuteAsync(token).ConfigureAwait(false);

            return await InstallTenantAsync(tenant, anchors, token).ConfigureAwait(false);
        }

        public async Task<int> InstallTenantAsync(int tenant, SeedAnchorsRow anchors,
            CancellationToken token = default)
        {
            var definitions = new ProcessDefinitionRepository(dbContext, tenant, Installer);
            var versions = new ProcessDefinitionVersionRepository(dbContext, Installer);
            var installed = 0;

            foreach (var library in ProcessLibrary.Definitions)
            {
                var existing = await definitions.GetByKeyAsync((byte)library.Kind, library.Key, token)
                    .ConfigureAwait(false);

                if (existing is not null)
                {
                    if (existing.ProcessTypeId is null && library.ProcessTypeId is { } typeId)
                    {
                        await definitions.UpdateProcessTypeIdWhereNullAsync(existing.Id, (short)typeId, token)
                            .ConfigureAwait(false);
                    }

                    installed += await UpgradeAsync(existing, library, versions, token).ConfigureAwait(false);

                    continue;
                }

                var inspected = guard.Inspect(new ProcessDefinitionSubmission(tenant, library.Kind, library.Name,
                    Encoding.UTF8.GetBytes(library.Xml)));

                if (!inspected.IsAccepted || inspected.Definition is null)
                {
                    log.Error($"ProcessLibrary: '{library.Key}' no longer passes deployment guard version " +
                              $"{guard.Version} ({string.Join(", ", inspected.Findings.Select(f => f.Code).Distinct())}); " +
                              "it was not installed.");

                    continue;
                }

                var guarded = inspected.Definition;

                var definition = await definitions.InsertAsync(new ProcessDefinition
                {
                    DefinitionKey = guarded.DefinitionKey,
                    KindId = (byte)library.Kind,
                    Name = library.Name,
                    ProcessTypeId = (short?)library.ProcessTypeId
                }, token).ConfigureAwait(false);

                await InsertVersionAsync(definition.Id, 1, library, guarded, versions, token).ConfigureAwait(false);

                installed++;
            }

            if (anchors.TenantRegistryId != tenant || anchors.CaseWorkflowId is null
                                                   || anchors.CaseWorkflowGuid is null)
            {
                return installed;
            }

            await BindDemonstrationAsync(tenant, anchors.EntityAnalysisModelGuid, anchors.CaseWorkflowId.Value,
                anchors.CaseWorkflowGuid.Value, token).ConfigureAwait(false);
            await InstallDraftsAsync(tenant, definitions, versions, token).ConfigureAwait(false);

            return installed;
        }

        private async Task InstallDraftsAsync(
            int tenant, ProcessDefinitionRepository definitions, ProcessDefinitionVersionRepository versions,
            CancellationToken token)
        {
            foreach (var draft in ProcessLibrary.DemonstrationDrafts)
            {
                if (await definitions.GetByKeyAsync((byte)draft.Kind, draft.Key, token).ConfigureAwait(false) is not
                    null)
                {
                    continue;
                }

                var inspected = guard.Inspect(new ProcessDefinitionSubmission(tenant, draft.Kind, draft.Name,
                    Encoding.UTF8.GetBytes(draft.Xml)));

                if (!inspected.IsAccepted || inspected.Definition is null)
                {
                    log.Error($"ProcessLibrary: draft '{draft.Key}' does not pass deployment guard version " +
                              $"{guard.Version} ({string.Join(", ", inspected.Findings.Select(f => f.Code).Distinct())}).");

                    continue;
                }

                var definition = await definitions.InsertAsync(new ProcessDefinition
                {
                    DefinitionKey = inspected.Definition.DefinitionKey,
                    KindId = (byte)draft.Kind,
                    Name = draft.Name,
                    ProcessTypeId = (short?)draft.ProcessTypeId
                }, token).ConfigureAwait(false);

                await versions.InsertAsync(new ProcessDefinitionVersion
                {
                    ProcessDefinitionId = definition.Id,
                    VersionNumber = 1,
                    StatusId = (byte)ProcessDefinitionVersionStatus.Draft,
                    Content = draft.Xml,
                    ContentHash = inspected.Definition.ContentHash,
                    GuardVersion = inspected.Definition.GuardVersion,
                    HistoryTimeToLiveDays = inspected.Definition.HistoryTimeToLiveDays,
                    TopicsJson = ProcessDefinitionMapper.ToJson(inspected.Definition.Topics),
                    CalledKeysJson = ProcessDefinitionMapper.ToJson(inspected.Definition.CalledDefinitionKeys),
                    DecisionKeysJson = ProcessDefinitionMapper.ToJson(inspected.Definition.DecisionKeys),
                    RequiredPermissionsJson = "[]"
                }, token).ConfigureAwait(false);
            }
        }

        private async Task<int> UpgradeAsync(
            ProcessDefinition existing, ProcessLibraryDefinition library, ProcessDefinitionVersionRepository versions,
            CancellationToken token)
        {
            var latest = (await versions.ListByDefinitionIdsAsync([existing.Id], token).ConfigureAwait(false))
                .OrderByDescending(o => o.VersionNumber).FirstOrDefault();

            if (latest is null || latest.SubmittedUser != Installer || latest.DecisionReason is null)
            {
                return 0;
            }

            var suspendedByTheCatalogue = latest.StatusId == (byte)ProcessDefinitionVersionStatus.Suspended
                                          && (latest.DecisionReason.StartsWith(
                                                  ProcessCatalogueReconciler.GuardRefusalReasonPrefix,
                                                  StringComparison.Ordinal)
                                              || string.Equals(latest.DecisionReason,
                                                  ProcessCatalogueReconciler.HashMismatchReason,
                                                  StringComparison.Ordinal));

            if (!suspendedByTheCatalogue
                && !latest.DecisionReason.StartsWith(InstalledReasonPrefix, StringComparison.Ordinal))
            {
                return 0;
            }

            var inspected = guard.Inspect(new ProcessDefinitionSubmission(existing.TenantRegistryId, library.Kind,
                library.Name, Encoding.UTF8.GetBytes(library.Xml)));

            if (!inspected.IsAccepted || inspected.Definition is null)
            {
                log.Error($"ProcessLibrary: '{library.Key}' no longer passes deployment guard version " +
                          $"{guard.Version} ({string.Join(", ", inspected.Findings.Select(f => f.Code).Distinct())}); " +
                          "it was not upgraded.");

                return 0;
            }

            if (!suspendedByTheCatalogue
                && string.Equals(latest.ContentHash, inspected.Definition.ContentHash, StringComparison.Ordinal))
            {
                return 0;
            }

            var inserted = await InsertVersionAsync(existing.Id, latest.VersionNumber + 1, library,
                inspected.Definition, versions, token).ConfigureAwait(false);

            await versions.MarkApprovedVersionsAsync(existing.Id, inserted.Id,
                ProcessDefinitionVersionStatus.Superseded,
                token).ConfigureAwait(false);

            log.Info($"ProcessLibrary: '{library.Key}' of tenant {existing.TenantRegistryId} was upgraded to " +
                     $"version {inserted.VersionNumber}.");

            return 1;
        }

        private static Task<ProcessDefinitionVersion> InsertVersionAsync(
            int definitionId, int versionNumber, ProcessLibraryDefinition library, GuardedDefinition guarded,
            ProcessDefinitionVersionRepository versions, CancellationToken token)
        {
            var now = DateTime.UtcNow;

            return versions.InsertAsync(new ProcessDefinitionVersion
            {
                ProcessDefinitionId = definitionId,
                VersionNumber = versionNumber,
                StatusId = (byte)ProcessDefinitionVersionStatus.Approved,
                Content = library.Xml,
                ContentHash = guarded.ContentHash,
                GuardVersion = guarded.GuardVersion,
                HistoryTimeToLiveDays = guarded.HistoryTimeToLiveDays,
                TopicsJson = ProcessDefinitionMapper.ToJson(guarded.Topics),
                CalledKeysJson = ProcessDefinitionMapper.ToJson(guarded.CalledDefinitionKeys),
                DecisionKeysJson = ProcessDefinitionMapper.ToJson(guarded.DecisionKeys),
                RequiredPermissionsJson = "[]",
                RunAsUser = library.RunAsUser,
                SubmittedUser = Installer,
                SubmittedDate = now,
                DecidedUser = Installer,
                DecidedDate = now,
                DecisionReason = $"{InstalledReasonPrefix} {library.Description}"
            }, token);
        }

        private static async Task BindDemonstrationModelAsync(
            Guid? modelGuid, ProcessDefinitionRepository definitions, ProcessBindingRepository bindings,
            CancellationToken token)
        {
            if (modelGuid is null
                || await definitions.GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, ProcessLibrary.ApprovalReviewKey,
                    token).ConfigureAwait(false) is null
                || await bindings.GetByEntityAsync((short)ProcessBindingEntityKind.Model, modelGuid.Value, 9, token)
                    .ConfigureAwait(false) is not null)
            {
                return;
            }

            await bindings.InsertAsync(new ProcessBinding
            {
                EntityKindId = (short)ProcessBindingEntityKind.Model,
                EntityGuid = modelGuid.Value,
                DecisionKindId = 9,
                DefinitionKey = ProcessLibrary.ApprovalReviewKey,
                ModeId = 2,
                VariableMappingJson = "{}",
                ReEntrant = false,
                Enabled = true,
                RequiredApprovers = 1,
                AllowOutside = true
            }, token).ConfigureAwait(false);
        }

        private async Task BindDemonstrationAsync(int tenant, Guid? modelGuid, int workflowId, Guid workflowGuid,
            CancellationToken token)
        {
            var definitions = new ProcessDefinitionRepository(dbContext, tenant, Installer);
            var bindings = new ProcessBindingRepository(dbContext, tenant, Installer);

            foreach (var (kind, process) in demonstrationBindings)
            {
                if (await definitions.GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, process, token)
                        .ConfigureAwait(false) is null
                    || await bindings.GetByEntityAsync((short)ProcessBindingEntityKind.Workflow, workflowGuid,
                        (short)kind, token).ConfigureAwait(false) is not null)
                {
                    continue;
                }

                await bindings.InsertAsync(new ProcessBinding
                {
                    EntityKindId = (short)ProcessBindingEntityKind.Workflow,
                    EntityGuid = workflowGuid,
                    DecisionKindId = (short)kind,
                    DefinitionKey = process,
                    ModeId = 2,
                    VariableMappingJson = "{}",
                    ReEntrant = false,
                    Enabled = kind == CaseDecisionKind.Close,
                    RequiredApprovers = 1,
                    AllowOutside = true
                }, token).ConfigureAwait(false);
            }

            await BindDemonstrationModelAsync(modelGuid, definitions, bindings, token).ConfigureAwait(false);

            var hooks = new ProcessHookRepository(dbContext, tenant, Installer);

            foreach (var (name, eventKind, process, mode, message, enabled) in demonstrationHooks)
            {
                if (await definitions.GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, process, token)
                        .ConfigureAwait(false) is null
                    || await hooks.ExistsByScopeIdEventKindIdModeIdDefinitionKeyAsync(workflowId, (short)eventKind,
                        (short)mode, process, token).ConfigureAwait(false))
                {
                    continue;
                }

                await hooks.InsertAsync(new ProcessHook
                {
                    Name = name,
                    EventKindId = (short)eventKind,
                    ScopeId = workflowId,
                    ModeId = (short)mode,
                    MessageName = message,
                    DefinitionKey = process,
                    ReEntrant = false,
                    Enabled = enabled,
                    DedupePerBusinessKey = mode == ProcessHookMode.Start,
                    MaxStartsPerMinute = 60,
                    MaxConcurrentInstances = 100
                }, token).ConfigureAwait(false);
            }
        }
    }
}