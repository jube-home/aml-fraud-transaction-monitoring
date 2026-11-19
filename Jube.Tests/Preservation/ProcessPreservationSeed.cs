/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Process.Guard;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Newtonsoft.Json;
using ProcessDocuments = Jube.Test.Process.ProcessDocuments;

namespace Jube.Test.Preservation
{
    internal static class ProcessPreservationSeed
    {
        public const string ReviewKey = "pres-review";
        public const string RiskKey = "risk_band";
        public const string SourceDeploymentId = "dep-from-source";
        public const string SourceEngineDefinitionId = "pres-review:2:source";
        public const string Maker = "ZzTestProcessMaker";
        public const string Checker = "ZzTestProcessChecker";
        public const int UnknownWorkflowId = 987654;

        public static readonly DateTime SubmittedDate = new(2026, 11, 1, 9, 30, 0, DateTimeKind.Utc);
        public static readonly DateTime DecidedDate = new(2026, 11, 2, 10, 45, 0, DateTimeKind.Utc);
        public static readonly DateTime DeployedDate = new(2026, 11, 2, 10, 46, 0, DateTimeKind.Utc);

        public static string Review(string note)
        {
            return ProcessDocuments.Plain(id: ReviewKey).Replace("Does the demonstration step.", note);
        }

        public static string Hash(string content)
        {
            var result = new ProcessDefinitionGuard().Inspect(ProcessDocuments.Bpmn(content, "Review"));

            return result.Definition!.ContentHash;
        }

        public static async Task<ProcessPreservationSource> SeedAsync(DatabaseFixture fx, PreservationHarness harness,
            string label)
        {
            var tenant = await harness.CreateTenantAsync(label);
            await using var dbContext = fx.GetDbContext();

            var modelGuid = Guid.NewGuid();

            var modelId = await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}Pp{label}{Guid.NewGuid():N}"[..40],
                Guid = modelGuid,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                TenantRegistryId = tenant.Id,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = tenant.UserName
            });

            var workflowGuid = Guid.NewGuid();

            var workflowId = await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflow
            {
                Guid = workflowGuid,
                Name = $"{DatabaseFixture.Prefix}PpWorkflow{label}",
                EntityAnalysisModelId = modelId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = tenant.UserName
            });

            var statusGuid = Guid.NewGuid();

            await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowStatus
            {
                Guid = statusGuid,
                CaseWorkflowId = workflowId,
                Name = "Open",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Priority = 3,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = tenant.UserName
            });

            var definitions = new ProcessDefinitionRepository(dbContext, tenant.Id, tenant.UserName);
            var versions = new ProcessDefinitionVersionRepository(dbContext, tenant.UserName);

            var review = await definitions.InsertAsync(new ProcessDefinition
                { DefinitionKey = ReviewKey, KindId = 1, Name = "Review" });

            var one = Review("Step one.");
            var two = Review("Step two.");
            var three = Review("Step three.");
            var four = Review("Step four.");

            await versions.InsertAsync(Version(review.Id, 1, ProcessDefinitionVersionStatus.Superseded, one,
                tenant.UserName));

            var approved = Version(review.Id, 2, ProcessDefinitionVersionStatus.Approved, two, tenant.UserName);
            approved.SubmittedUser = Maker;
            approved.SubmittedDate = SubmittedDate;
            approved.DecidedUser = Checker;
            approved.DecidedDate = DecidedDate;
            approved.RequiredPermissionsJson = "[81]";
            approved.DeploymentId = SourceDeploymentId;
            approved.EngineDefinitionId = SourceEngineDefinitionId;
            approved.DeployedDate = DeployedDate;
            await versions.InsertAsync(approved);

            var rejected = Version(review.Id, 3, ProcessDefinitionVersionStatus.Rejected, three, tenant.UserName);
            rejected.SubmittedUser = Maker;
            rejected.SubmittedDate = SubmittedDate;
            rejected.DecidedUser = Checker;
            rejected.DecidedDate = DecidedDate;
            rejected.DecisionReason = "The purpose is not clear.";
            await versions.InsertAsync(rejected);

            await versions.InsertAsync(Version(review.Id, 4, ProcessDefinitionVersionStatus.Draft, four,
                tenant.UserName));

            var risk = await definitions.InsertAsync(new ProcessDefinition
                { DefinitionKey = RiskKey, KindId = 2, Name = "Risk band" });

            var dmn = Version(risk.Id, 1, ProcessDefinitionVersionStatus.Approved, ProcessDocuments.Dmn,
                tenant.UserName, true);

            dmn.DecidedUser = Checker;
            dmn.DecidedDate = DecidedDate;
            dmn.DeploymentId = "dep-dmn-source";
            dmn.EngineDefinitionId = "risk_band:1:source";
            await versions.InsertAsync(dmn);

            var offers = new ProcessOfferRepository(dbContext, tenant.Id, tenant.UserName);
            await offers.ReplaceAsync(ProcessOfferRepository.StatusKind, statusGuid, [ReviewKey]);
            await offers.ReplaceAsync(ProcessOfferRepository.WorkflowKind, workflowGuid, [ReviewKey]);

            var binding = await new ProcessBindingRepository(dbContext, tenant.Id, tenant.UserName).InsertAsync(
                new ProcessBinding
                {
                    EntityKindId = 4,
                    EntityGuid = workflowGuid,
                    DefinitionKey = ReviewKey,
                    ModeId = 1,
                    ReEntrant = false,
                    Enabled = true,
                    DecisionKindId = 0,
                    CompletionPolicyId = 1,
                    RequiredApprovers = 1,
                    AllowOutside = false,
                    ExpireAfterHours = 48
                });

            var hooks = new ProcessHookRepository(dbContext, tenant.Id, tenant.UserName);

            await hooks.InsertAsync(Hook("Bound hook", null, binding.Id));
            var scoped = await hooks.InsertAsync(Hook("Scoped hook", workflowId, null));
            await hooks.InsertAsync(Hook("Orphan hook", UnknownWorkflowId, null));

            await new WorkingCalendarRepository(dbContext, tenant.Id, tenant.UserName).ReplaceAsync("Europe/London",
                [(1, 540, 1020), (2, 540, 1020)], [(new DateTime(2026, 12, 25), "Christmas Day")]);

            return new ProcessPreservationSource(tenant, modelId, modelGuid, workflowId, workflowGuid, statusGuid,
                binding.Id, scoped.Id);
        }

        public static ProcessHook Hook(string name, int? scopeId, int? bindingId)
        {
            return new ProcessHook
            {
                Name = name,
                EventKindId = 1,
                ScopeId = scopeId,
                ModeId = 1,
                DefinitionKey = ReviewKey,
                ReEntrant = false,
                Enabled = true,
                DedupePerBusinessKey = true,
                MaxStartsPerMinute = 60,
                MaxConcurrentInstances = 100,
                BindingId = bindingId,
                CompletionPolicyId = 1
            };
        }

        public static ProcessDefinitionVersion Version(int definitionId, int number,
            ProcessDefinitionVersionStatus status, string content, string user, bool dmn = false)
        {
            var guarded = new ProcessDefinitionGuard().Inspect(dmn
                ? ProcessDocuments.DmnSubmission(content)
                : ProcessDocuments.Bpmn(content, "Review")).Definition!;

            return new ProcessDefinitionVersion
            {
                ProcessDefinitionId = definitionId,
                VersionNumber = number,
                StatusId = (byte)status,
                Content = content,
                ContentHash = guarded.ContentHash,
                GuardVersion = guarded.GuardVersion,
                HistoryTimeToLiveDays = guarded.HistoryTimeToLiveDays,
                TopicsJson = JsonConvert.SerializeObject(guarded.Topics),
                CalledKeysJson = JsonConvert.SerializeObject(guarded.CalledDefinitionKeys),
                DecisionKeysJson = JsonConvert.SerializeObject(guarded.DecisionKeys),
                RunAsUser = dmn ? null : user
            };
        }

        public static async Task CleanAsync(DbContext dbContext, IReadOnlyCollection<int> tenantIds)
        {
            if (tenantIds.Count == 0)
            {
                return;
            }

            await dbContext.ProcessInstance.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            await dbContext.ProcessHook.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            await dbContext.ProcessBinding.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            await dbContext.ProcessOffer.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();

            var definitionIds = await dbContext.ProcessDefinition.Where(w => tenantIds.Contains(w.TenantRegistryId))
                .Select(s => s.Id).ToListAsync();

            await dbContext.ProcessDefinitionVersion.Where(w => definitionIds.Contains(w.ProcessDefinitionId))
                .DeleteAsync();

            await dbContext.ProcessDefinition.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();

            var calendarIds = await dbContext.WorkingCalendar.Where(w => tenantIds.Contains(w.TenantRegistryId))
                .Select(s => s.Id).ToListAsync();

            await dbContext.WorkingCalendarDay.Where(w => calendarIds.Contains(w.WorkingCalendarId)).DeleteAsync();
            await dbContext.WorkingCalendarHoliday.Where(w => calendarIds.Contains(w.WorkingCalendarId)).DeleteAsync();
            await dbContext.WorkingCalendar.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
        }
    }
}
