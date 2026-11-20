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
using Jube.Dto.Options;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Repository.ProcessDefinition;
using LinqToDB;
using LinqToDB.Async;
using log4net;

namespace Jube.Service.Process.Library
{
    public sealed class ProcessLibraryInstaller(DbContext dbContext, IProcessDefinitionGuard guard, ILog log)
    {
        public const string Installer = "Administrator";
        public const string InstalledReasonPrefix = "Installed by Jube.";
        public const string DemonstrationWorkflow = "Detailed Account Financial Transactions Cases";

        private static readonly (CaseDecisionKind Kind, string Process)[] demonstrationBindings =
        [
            (CaseDecisionKind.Close, ProcessLibrary.DecisionReviewKey),
            (CaseDecisionKind.Reopen, ProcessLibrary.DecisionReviewKey),
            (CaseDecisionKind.HoldRelease, ProcessLibrary.DecisionReviewKey),
            (CaseDecisionKind.HoldRefuse, ProcessLibrary.DecisionReviewKey)
        ];

        public const string DemonstrationModel = "90c425fd-101a-420b-91d1-cb7a24a969cc";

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
            var tenants = await dbContext.TenantRegistry
                .Where(w => w.Deleted == 0 || w.Deleted == null)
                .Select(s => s.Id).ToListAsync(token).ConfigureAwait(false);

            var installed = 0;

            foreach (var tenant in tenants)
            {
                token.ThrowIfCancellationRequested();

                installed += await InstallTenantAsync(tenant, token).ConfigureAwait(false);
            }

            return installed;
        }

        public async Task<int> InstallTenantAsync(int tenant, CancellationToken token = default)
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
                    Name = library.Name
                }, token).ConfigureAwait(false);

                await InsertVersionAsync(definition.Id, 1, library, guarded, versions, token).ConfigureAwait(false);

                installed++;
            }

            await BindDemonstrationAsync(tenant, token).ConfigureAwait(false);

            return installed;
        }

        private async Task<int> UpgradeAsync(
            ProcessDefinition existing, ProcessLibraryDefinition library, ProcessDefinitionVersionRepository versions,
            CancellationToken token)
        {
            var latest = (await versions.ListByDefinitionIdsAsync([existing.Id], token).ConfigureAwait(false))
                .OrderByDescending(o => o.VersionNumber).FirstOrDefault();

            if (latest is null || latest.SubmittedUser != Installer
                               || latest.DecisionReason is null
                               || !latest.DecisionReason.StartsWith(InstalledReasonPrefix, StringComparison.Ordinal))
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

            if (string.Equals(latest.ContentHash, inspected.Definition.ContentHash, StringComparison.Ordinal))
            {
                return 0;
            }

            var inserted = await InsertVersionAsync(existing.Id, latest.VersionNumber + 1, library,
                inspected.Definition, versions, token).ConfigureAwait(false);

            await versions.MarkApprovedVersionsAsync(existing.Id, inserted.Id, ProcessDefinitionVersionStatus.Superseded,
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

        private async Task BindDemonstrationModelAsync(
            int tenant, ProcessDefinitionRepository definitions, ProcessBindingRepository bindings,
            CancellationToken token)
        {
            var modelGuid = Guid.Parse(DemonstrationModel);

            if (!await dbContext.EntityAnalysisModel.AnyAsync(w => w.Guid == modelGuid && w.TenantRegistryId == tenant
                                                                   && (w.Deleted == 0 || w.Deleted == null), token)
                    .ConfigureAwait(false)
                || await definitions.GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, ProcessLibrary.ApprovalReviewKey,
                    token).ConfigureAwait(false) is null
                || await bindings.GetByEntityAsync((short)ProcessBindingEntityKind.Model, modelGuid, 9, token)
                    .ConfigureAwait(false) is not null)
            {
                return;
            }

            await bindings.InsertAsync(new Data.Poco.ProcessBinding
            {
                EntityKindId = (short)ProcessBindingEntityKind.Model,
                EntityGuid = modelGuid,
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

        private async Task BindDemonstrationAsync(int tenant, CancellationToken token)
        {
            var workflow = await (from w in dbContext.CaseWorkflow
                                  from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId).DefaultIfEmpty()
                                  where w.Name == DemonstrationWorkflow && (w.Deleted == 0 || w.Deleted == null)
                                        && (w.TenantRegistryId ?? m.TenantRegistryId) == tenant
                                  orderby w.Id
                                  select new { w.Id, w.Guid }).FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (workflow is null)
            {
                return;
            }

            var definitions = new ProcessDefinitionRepository(dbContext, tenant, Installer);
            var bindings = new ProcessBindingRepository(dbContext, tenant, Installer);

            foreach (var (kind, process) in demonstrationBindings)
            {
                if (await definitions.GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, process, token)
                        .ConfigureAwait(false) is null
                    || await bindings.GetByEntityAsync((short)ProcessBindingEntityKind.Workflow, workflow.Guid,
                        (short)kind, token).ConfigureAwait(false) is not null)
                {
                    continue;
                }

                await bindings.InsertAsync(new Data.Poco.ProcessBinding
                {
                    EntityKindId = (short)ProcessBindingEntityKind.Workflow,
                    EntityGuid = workflow.Guid,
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

            await BindDemonstrationModelAsync(tenant, definitions, bindings, token).ConfigureAwait(false);

            var hooks = new ProcessHookRepository(dbContext, tenant, Installer);

            foreach (var (name, eventKind, process, mode, message, enabled) in demonstrationHooks)
            {
                if (await definitions.GetByKeyAsync((byte)ProcessDefinitionKind.Bpmn, process, token)
                        .ConfigureAwait(false) is null
                    || await dbContext.ProcessHook.AnyAsync(w => w.TenantRegistryId == tenant
                                                                 && w.Deleted == 0
                                                                 && w.ScopeId == workflow.Id
                                                                 && w.EventKindId == (short)eventKind
                                                                 && w.ModeId == (short)mode
                                                                 && w.DefinitionKey == process,
                        token).ConfigureAwait(false))
                {
                    continue;
                }

                await hooks.InsertAsync(new Data.Poco.ProcessHook
                {
                    Name = name,
                    EventKindId = (short)eventKind,
                    ScopeId = workflow.Id,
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
