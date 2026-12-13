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
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.PreservationSnapshot;
using Jube.Preservation.Models;
using Jube.Process;
using Jube.Process.Guard;
using Jube.Service.Exceptions.Repository.Preservation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using ProcessDocuments = Jube.Test.Process.ProcessDocuments;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessPreservationTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly PreservationHarness harness = new(fx);
        private readonly List<int> tenantIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await ProcessPreservationSeed.CleanAsync(dbContext, tenantIds);
        }

        private async Task<ProcessPreservationSource> SourceAsync(string label)
        {
            var source = await ProcessPreservationSeed.SeedAsync(fx, harness, label);
            tenantIds.Add(source.Tenant.Id);

            return source;
        }

        private async Task<PreservationTenant> TargetAsync(string label)
        {
            var target = await harness.CreateTenantAsync(label);
            tenantIds.Add(target.Id);

            return target;
        }

        private Task<byte[]> ExportAsync(PreservationTenant tenant)
        {
            return harness.ExportAsync(tenant, PreservationHarness.ExportOptionsFor());
        }

        private async Task<List<(ProcessDefinition Definition, List<ProcessDefinitionVersion> Versions)>>
            DefinitionsAsync(int tenantId)
        {
            await using var dbContext = fx.GetDbContext();

            var definitions = await dbContext.ProcessDefinition
                .Where(w => w.Deleted == 0 && w.TenantRegistryId == tenantId)
                .OrderBy(o => o.DefinitionKey).ToListAsync();

            var versions = await dbContext.ProcessDefinitionVersion
                .Where(w => definitions.Select(s => s.Id).Contains(w.ProcessDefinitionId))
                .OrderBy(o => o.VersionNumber).ToListAsync();

            return [.. definitions.Select(d => (d, versions.Where(w => w.ProcessDefinitionId == d.Id).ToList()))];
        }

        private async Task<(Guid Workflow, Guid Status, int WorkflowId, Guid Model)> TargetCaseEntitiesAsync(
            int tenantId)
        {
            await using var dbContext = fx.GetDbContext();

            var model = await dbContext.EntityAnalysisModel.SingleAsync(w =>
                w.TenantRegistryId == tenantId && (w.Deleted == 0 || w.Deleted == null));

            var workflow = await dbContext.CaseWorkflow.SingleAsync(w =>
                w.EntityAnalysisModelId == model.Id && (w.Deleted == 0 || w.Deleted == null));

            var status = await dbContext.CaseWorkflowStatus.SingleAsync(w =>
                w.CaseWorkflowId == workflow.Id && (w.Deleted == 0 || w.Deleted == null));

            return (workflow.Guid, status.Guid, workflow.Id, model.Guid);
        }

        [Fact]
        public async Task ProcessConfigurationRoundTripsIntoAnotherTenantWithItsReferencesRemappedAsync()
        {
            var source = await SourceAsync("RtS");
            var target = await TargetAsync("RtT");
            var bytes = await ExportAsync(source.Tenant);

            await harness.ImportAsync(target, bytes);

            var sourceDefinitions = await DefinitionsAsync(source.Tenant.Id);
            var targetDefinitions = await DefinitionsAsync(target.Id);

            targetDefinitions.Select(s => (s.Definition.KindId, s.Definition.DefinitionKey, s.Definition.Name))
                .Should().Equal(sourceDefinitions.Select(s =>
                    (s.Definition.KindId, s.Definition.DefinitionKey, s.Definition.Name)));

            targetDefinitions.Select(s => s.Definition.Guid).Should()
                .NotIntersectWith(sourceDefinitions.Select(s => s.Definition.Guid));

            foreach (var (definition, versions) in targetDefinitions)
            {
                definition.TenantRegistryId.Should().Be(target.Id);

                var original = sourceDefinitions.Single(s => s.Definition.DefinitionKey == definition.DefinitionKey)
                    .Versions;

                versions.Select(s => (s.VersionNumber, s.StatusId, s.ContentHash, s.Content, s.RunAsUser,
                        s.RequiredPermissionsJson, s.SubmittedUser, s.SubmittedDate, s.DecidedUser, s.DecidedDate,
                        s.DecisionReason, s.TopicsJson))
                    .Should().Equal(original.Select(s => (s.VersionNumber, s.StatusId, s.ContentHash, s.Content,
                            s.RunAsUser, s.RequiredPermissionsJson, s.SubmittedUser, s.SubmittedDate, s.DecidedUser,
                            s.DecidedDate, s.DecisionReason, s.TopicsJson)),
                        "versions, their approval history and their content travel verbatim");
            }

            var review = targetDefinitions.Single(s => s.Definition.DefinitionKey == ProcessPreservationSeed.ReviewKey)
                .Versions.Single(s => s.StatusId == (byte)ProcessDefinitionVersionStatus.Approved);

            review.SubmittedUser.Should().Be(ProcessPreservationSeed.Maker);
            review.DecidedUser.Should().Be(ProcessPreservationSeed.Checker);
            review.DecidedDate.Should().Be(ProcessPreservationSeed.DecidedDate);
            review.GuardVersion.Should().Be(new ProcessDefinitionGuard().Version);

            targetDefinitions.SelectMany(s => s.Versions).Where(w =>
                    w.StatusId == (byte)ProcessDefinitionVersionStatus.Approved)
                .Should().OnlyContain(o => o.DeploymentId == null && o.EngineDefinitionId == null
                                                                  && o.DeployedDate == null,
                    "an imported approved version has never been deployed to this environment's engine, so the " +
                    "reconciler must deploy it");

            var entities = await TargetCaseEntitiesAsync(target.Id);

            entities.Workflow.Should().NotBe(source.WorkflowGuid, "the case workflow was re-keyed on import");
            entities.Status.Should().NotBe(source.StatusGuid);

            await using var dbContext = fx.GetDbContext();

            var offers = await dbContext.ProcessOffer.Where(w => w.Deleted == 0 && w.TenantRegistryId == target.Id)
                .OrderBy(o => o.EntityKindId).ToListAsync();

            offers.Select(s => (s.EntityKindId, s.EntityGuid, s.DefinitionKey, s.SortOrder)).Should().Equal(
                (3, entities.Status, ProcessPreservationSeed.ReviewKey, 0),
                (4, entities.Workflow, ProcessPreservationSeed.ReviewKey, 0));

            offers.Select(s => s.Guid).Should().NotIntersectWith(
                await dbContext.ProcessOffer.Where(w => w.Deleted == 0 && w.TenantRegistryId == source.Tenant.Id)
                    .Select(s => s.Guid).ToListAsync());

            var binding =
                await dbContext.ProcessBinding.SingleAsync(w => w.Deleted == 0 && w.TenantRegistryId == target.Id);

            binding.EntityGuid.Should().Be(entities.Workflow);
            binding.EntityKindId.Should().Be(4);
            binding.ExpireAfterHours.Should().Be(48);
            binding.CreatedUser.Should().Be(target.UserName);
            binding.Id.Should().NotBe(source.BindingId);

            var hooks = await dbContext.ProcessHook.Where(w => w.Deleted == 0 && w.TenantRegistryId == target.Id)
                .OrderBy(o => o.Name).ToListAsync();

            hooks.Select(s => s.Name).Should().Equal("Bound hook", "Scoped hook");
            hooks.Single(s => s.Name == "Bound hook").BindingId.Should().Be(binding.Id);
            hooks.Single(s => s.Name == "Scoped hook").ScopeId.Should().Be(entities.WorkflowId);

            var calendar =
                await dbContext.WorkingCalendar.SingleAsync(w => w.Deleted == 0 && w.TenantRegistryId == target.Id);

            calendar.TimeZoneId.Should().Be("Europe/London");

            (await dbContext.WorkingCalendarDay.Where(w => w.Deleted == 0 && w.WorkingCalendarId == calendar.Id)
                    .OrderBy(o => o.DayOfWeekId).ToListAsync())
                .Select(s => (s.DayOfWeekId, s.StartMinute, s.EndMinute))
                .Should().Equal((1, 540, 1020), (2, 540, 1020));

            (await dbContext.WorkingCalendarHoliday.Where(w => w.Deleted == 0 && w.WorkingCalendarId == calendar.Id)
                    .ToListAsync())
                .Select(s => (s.HolidayDate, s.Name)).Should().Equal((new DateTime(2026, 12, 25), "Christmas Day"));

            (await DefinitionsAsync(source.Tenant.Id)).Should().HaveCount(2, "the source is never changed");

            (await dbContext.ProcessHook.CountAsync(w => w.Deleted == 0 && w.TenantRegistryId == source.Tenant.Id))
                .Should().Be(3);
        }

        [Fact]
        public async Task AnImportReplacesTheTargetsExistingProcessConfigurationAsync()
        {
            var source = await SourceAsync("RpS");
            var target = await TargetAsync("RpT");

            await using (var dbContext = fx.GetDbContext())
            {
                var definition = await new Jube.Data.Repository.ProcessDefinitionRepository(dbContext, target.Id,
                    target.UserName).InsertAsync(new ProcessDefinition
                {
                    DefinitionKey = "target-only", KindId = 1, Name = "Target only"
                });

                await new Jube.Data.Repository.ProcessDefinitionVersionRepository(dbContext, target.UserName)
                    .InsertAsync(ProcessPreservationSeed.Version(definition.Id, 1,
                        ProcessDefinitionVersionStatus.Draft,
                        ProcessDocuments.Plain(id: "target-only"), target.UserName));

                await new Jube.Data.Repository.ProcessHookRepository(dbContext, target.Id, target.UserName)
                    .InsertAsync(ProcessPreservationSeed.Hook("Target hook", null, null));

                await new Jube.Data.Repository.WorkingCalendarRepository(dbContext, target.Id, target.UserName)
                    .ReplaceAsync("Asia/Tokyo", [(3, 60, 120)], []);
            }

            await harness.ImportAsync(target, await ExportAsync(source.Tenant));

            (await DefinitionsAsync(target.Id)).Select(s => s.Definition.DefinitionKey).Should()
                .Equal(ProcessPreservationSeed.ReviewKey, ProcessPreservationSeed.RiskKey)
                .And.NotContain("target-only");

            await using var check = fx.GetDbContext();

            (await check.ProcessHook.Where(w => w.Deleted == 0 && w.TenantRegistryId == target.Id).Select(s => s.Name)
                    .ToListAsync())
                .Should().BeEquivalentTo("Bound hook", "Scoped hook");

            (await check.WorkingCalendar.SingleAsync(w => w.Deleted == 0 && w.TenantRegistryId == target.Id)).TimeZoneId
                .Should().Be("Europe/London");

            var clearedDefinition = await check.ProcessDefinition
                .SingleAsync(w => w.TenantRegistryId == target.Id && w.DefinitionKey == "target-only");

            clearedDefinition.Deleted.Should().Be(1);
            clearedDefinition.DeletedDate.Should().NotBeNull();
            clearedDefinition.DeletedUser.Should().Be(target.UserName);
            clearedDefinition.ImportId.Should().NotBeNull();

            (await check.ProcessDefinitionVersion.Where(w => w.ProcessDefinitionId == clearedDefinition.Id)
                .ToListAsync()).Should().ContainSingle().Which.Should().Match<ProcessDefinitionVersion>(m =>
                m.Deleted == 1 && m.ImportId == clearedDefinition.ImportId);

            var clearedHook = await check.ProcessHook
                .SingleAsync(w => w.TenantRegistryId == target.Id && w.Name == "Target hook");

            clearedHook.Deleted.Should().Be(1);
            clearedHook.ImportId.Should().Be(clearedDefinition.ImportId);

            (await check.WorkingCalendar.CountAsync(w => w.TenantRegistryId == target.Id && w.Deleted == 1)).Should()
                .Be(1);

            (await check.WorkingCalendarDay.CountAsync(w => w.Deleted == 1 && w.ImportId == clearedDefinition.ImportId
                                                                           && w.StartMinute == 60)).Should().Be(1);
        }

        [Fact]
        public async Task AVersionAnInstanceRunsIsNeverDeletedAndTheNewApprovedVersionSupersedesItAsync()
        {
            var source = await SourceAsync("InS");
            var target = await TargetAsync("InT");
            int inUseId;

            await using (var dbContext = fx.GetDbContext())
            {
                var definitions = new Jube.Data.Repository.ProcessDefinitionRepository(dbContext, target.Id,
                    target.UserName);

                var versions = new Jube.Data.Repository.ProcessDefinitionVersionRepository(dbContext,
                    target.UserName);

                var review = await definitions.InsertAsync(new ProcessDefinition
                    { DefinitionKey = ProcessPreservationSeed.ReviewKey, KindId = 1, Name = "Review" });

                var local = ProcessPreservationSeed.Version(review.Id, 1, ProcessDefinitionVersionStatus.Approved,
                    ProcessPreservationSeed.Review("A local version nobody else has."), target.UserName);

                local.DeploymentId = "dep-local";
                local.EngineDefinitionId = "pres-review:1:local";
                inUseId = (await versions.InsertAsync(local)).Id;

                var onlyHere = await definitions.InsertAsync(new ProcessDefinition
                    { DefinitionKey = "target-running", KindId = 1, Name = "Running here" });

                var running = await versions.InsertAsync(ProcessPreservationSeed.Version(onlyHere.Id, 1,
                    ProcessDefinitionVersionStatus.Approved, ProcessDocuments.Plain(id: "target-running"),
                    target.UserName));

                foreach (var (versionId, key) in new[]
                         {
                             (inUseId, ProcessPreservationSeed.ReviewKey),
                             (running.Id, "target-running")
                         })
                {
                    await dbContext.InsertAsync(new ProcessInstance
                    {
                        Guid = Guid.NewGuid(),
                        TenantRegistryId = target.Id,
                        DefinitionKey = key,
                        DefinitionVersionId = versionId,
                        BusinessKey = "k-" + key,
                        DedupKey = Guid.NewGuid().ToString("N"),
                        StartedUser = target.UserName,
                        CreatedDate = DateTime.UtcNow,
                        StateId = 1
                    });
                }
            }

            await harness.ImportAsync(target, await ExportAsync(source.Tenant));

            var definitionsAfter = await DefinitionsAsync(target.Id);

            var review2 = definitionsAfter.Single(s => s.Definition.DefinitionKey == ProcessPreservationSeed.ReviewKey);

            review2.Versions.Single(s => s.Id == inUseId).StatusId.Should()
                .Be((byte)ProcessDefinitionVersionStatus.Retired,
                    "an instance still points at it, so the clear retires it and never deletes it");

            review2.Versions.Count(c => c.StatusId == (byte)ProcessDefinitionVersionStatus.Approved).Should()
                .Be(1);

            review2.Versions.Single(s => s.StatusId == (byte)ProcessDefinitionVersionStatus.Approved)
                .DecidedUser.Should().Be(ProcessPreservationSeed.Checker);

            review2.Versions.Select(s => s.VersionNumber).Should().OnlyHaveUniqueItems();

            var stillRunning = definitionsAfter.Single(s => s.Definition.DefinitionKey == "target-running");

            stillRunning.Versions.Should().ContainSingle().Which.StatusId.Should()
                .Be((byte)ProcessDefinitionVersionStatus.Retired,
                    "the package does not carry it and it cannot be deleted while an instance refers to it");

            await using var check = fx.GetDbContext();

            (await check.ProcessInstance.CountAsync(w => w.TenantRegistryId == target.Id)).Should().Be(2);
        }

        [Fact]
        public async Task RestoringASnapshotPutsTheApprovedVersionBackAndRemovesWhatWasAddedAfterItAsync()
        {
            var source = await SourceAsync("SnS");
            await using var library = new Jube.Preservation.Preservation(fx.GetApplicationDbContext(),
                source.Tenant.UserName,
                new ProcessDefinitionGuard());

            var snapshot = await library.SnapshotAsync(new ExportOptions { Lists = true, Dictionaries = true },
                (byte)PreservationSnapshotSource.PreservationPage, "ZzTest process snapshot");

            await using (var dbContext = fx.GetDbContext())
            {
                var review = await dbContext.ProcessDefinition.SingleAsync(w =>
                    w.TenantRegistryId == source.Tenant.Id && w.DefinitionKey == ProcessPreservationSeed.ReviewKey);

                var versions = new Jube.Data.Repository.ProcessDefinitionVersionRepository(dbContext,
                    source.Tenant.UserName);

                await versions.MarkApprovedVersionsAsync(review.Id, 0, ProcessDefinitionVersionStatus.Retired);

                await versions.InsertAsync(ProcessPreservationSeed.Version(review.Id, 5,
                    ProcessDefinitionVersionStatus.Approved,
                    ProcessPreservationSeed.Review("Added after the snapshot."),
                    source.Tenant.UserName));

                await dbContext.ProcessHook.Where(w => w.Deleted == 0 && w.TenantRegistryId == source.Tenant.Id)
                    .DeleteAsync();
            }

            await library.ImportSnapshotAsync(snapshot.Id);

            var versionsAfter = (await DefinitionsAsync(source.Tenant.Id))
                .Single(s => s.Definition.DefinitionKey == ProcessPreservationSeed.ReviewKey).Versions;

            versionsAfter.Select(s => s.VersionNumber).Should().Equal(1, 2, 3, 4);

            versionsAfter.Single(s => s.StatusId == (byte)ProcessDefinitionVersionStatus.Approved)
                .VersionNumber.Should().Be(2);

            await using var check = fx.GetDbContext();

            (await check.ProcessHook.CountAsync(w => w.Deleted == 0 && w.TenantRegistryId == source.Tenant.Id)).Should()
                .Be(2);
        }

        [Fact]
        public async Task AnImportedApprovedVersionIsDeployedByTheCatalogueReconcilerAsync()
        {
            var source = await SourceAsync("RcS");
            var target = await TargetAsync("RcT");

            await harness.ImportAsync(target, await ExportAsync(source.Tenant));

            var engine = new Process.ProcessDefinitionServiceFakeEngine();

            await using (var dbContext = fx.GetDbContext())
            {
                await new Jube.Service.Process.ProcessCatalogueReconciler(dbContext, engine, new ProcessTenantMapper(),
                    new ProcessDefinitionGuard(tools: Jube.Service.Process.Tools.ProcessToolRegistry.Default),
                    TestLog.NoOp).ReconcileOnceAsync();
            }

            engine.Deployments.Where(w => w.TenantRegistryId == target.Id).Select(s => s.DefinitionKey)
                .Should().BeEquivalentTo(ProcessPreservationSeed.ReviewKey, ProcessPreservationSeed.RiskKey);

            var approved = (await DefinitionsAsync(target.Id)).SelectMany(s => s.Versions)
                .Where(w => w.StatusId == (byte)ProcessDefinitionVersionStatus.Approved).ToList();

            approved.Should().HaveCount(2).And.OnlyContain(o => o.DeploymentId != null
                                                                && o.EngineDefinitionId != null
                                                                && o.DeployedDate != null);

            approved.Should().NotContain(c => c.DeploymentId == ProcessPreservationSeed.SourceDeploymentId);
        }

        [Fact]
        public async Task APackageFromBeforeProcessesWereCarriedLeavesTheTargetsProcessConfigurationAloneAsync()
        {
            var source = await SourceAsync("LgS");
            var target = await TargetAsync("LgT");
            var wrapper = PreservationHarness.Decrypt(await ExportAsync(source.Tenant));

            wrapper.Payload!.Process.Should().NotBeNull();
            wrapper.Payload.Process = null;

            await using (var dbContext = fx.GetDbContext())
            {
                await new Jube.Data.Repository.ProcessHookRepository(dbContext, target.Id, target.UserName)
                    .InsertAsync(ProcessPreservationSeed.Hook("Kept hook", null, null));
            }

            await harness.ImportAsync(target, PreservationHarness.Encrypt(wrapper));

            await using var check = fx.GetDbContext();

            (await check.ProcessHook.Where(w => w.Deleted == 0 && w.TenantRegistryId == target.Id).Select(s => s.Name)
                    .ToListAsync())
                .Should().Equal("Kept hook");
        }

        public static IEnumerable<object?[]> HostileTampering()
        {
            yield return
            [
                "a script task the guard forbids",
                ProcessPreservationSeed.ReviewKey,
                (Action<ProcessPayload>)(p => Tamper(p, v => v.Content = ProcessDocuments.Process(
                    "<bpmn:scriptTask id=\"t\" scriptFormat=\"groovy\"><bpmn:script>1</bpmn:script></bpmn:scriptTask>",
                    ProcessPreservationSeed.ReviewKey)))
            ];

            yield return
            [
                "a hash that does not match the content",
                ProcessPreservationSeed.ReviewKey,
                (Action<ProcessPayload>)(p => Tamper(p, v => v.ContentHash = new string('a', 64)))
            ];

            yield return
            [
                "content that is not xml",
                ProcessPreservationSeed.ReviewKey,
                (Action<ProcessPayload>)(p => Tamper(p, v => v.Content = "not a process"))
            ];

            yield return
            [
                "a definition key that is not the process id",
                "something-else",
                (Action<ProcessPayload>)(p => p.ProcessDefinition!.Single(s => s.DefinitionKey ==
                                                                               ProcessPreservationSeed.ReviewKey)
                    .DefinitionKey = "something-else")
            ];

            yield return
            [
                "two approved versions of one definition",
                null,
                (Action<ProcessPayload>)(p => p.ProcessDefinitionVersion!.Single(s =>
                        s.StatusId == (byte)ProcessDefinitionVersionStatus.Draft).StatusId =
                    (byte)ProcessDefinitionVersionStatus.Approved)
            ];

            yield return
            [
                "a status that does not exist",
                null,
                (Action<ProcessPayload>)(p => p.ProcessDefinitionVersion!.First().StatusId = 99)
            ];

            yield return
            [
                "a working calendar with an unknown time zone",
                null,
                (Action<ProcessPayload>)(p => p.WorkingCalendar!.Single().TimeZoneId = "Mars/Olympus")
            ];
        }

        private static void Tamper(ProcessPayload payload, Action<ProcessDefinitionVersion> change)
        {
            var approved = payload.ProcessDefinitionVersion!.Single(s =>
                s is { StatusId: (byte)ProcessDefinitionVersionStatus.Approved, RunAsUser: not null });

            change(approved);
        }

        [Theory]
        [MemberData(nameof(HostileTampering))]
        public async Task APackageWithContentTheGuardWouldRefuseIsRefusedBeforeAnythingChangesAsync(
            string description, string? namedKey, Action<ProcessPayload> tamper)
        {
            var source = await SourceAsync("HoS");
            var target = await TargetAsync("HoT");
            var targetModel = await harness.CreateModelAsync(target, "Ho");
            var wrapper = PreservationHarness.Decrypt(await ExportAsync(source.Tenant));

            tamper(wrapper.Payload!.Process!);

            await using var before = fx.GetDbContext();
            var snapshots = await before.PreservationSnapshot.CountAsync(w => w.TenantRegistryId == target.Id);

            var act = () => harness.ImportAsync(target, PreservationHarness.Encrypt(wrapper));

            if (namedKey != null)
            {
                (await act.Should().ThrowAsync<ProcessDefinitionRefusedPreservationException>(description))
                    .Which.DefinitionKey.Should().Be(namedKey);
            }
            else
            {
                await act.Should().ThrowAsync<InvalidPreservationFileException>(description);
            }

            await using var check = fx.GetDbContext();

            (await check.EntityAnalysisModel.CountAsync(w => w.Id == targetModel && w.Deleted == 0)).Should().Be(1);
            (await DefinitionsAsync(target.Id)).Should().BeEmpty();
            (await check.PreservationSnapshot.CountAsync(w => w.TenantRegistryId == target.Id)).Should()
                .Be(snapshots, "a refused package takes no automatic snapshot");
        }

        [Fact]
        public async Task AFailureWhileImportingProcessConfigurationRollsTheWholeImportBackAsync()
        {
            var source = await SourceAsync("RbS");
            var target = await TargetAsync("RbT");
            var targetModel = await harness.CreateModelAsync(target, "Rb");
            var wrapper = PreservationHarness.Decrypt(await ExportAsync(source.Tenant));

            wrapper.Payload!.Process!.ProcessHook!.First().Name = new string('x', 500);

            await using (var dbContext = fx.GetDbContext())
            {
                await new Jube.Data.Repository.ProcessHookRepository(dbContext, target.Id, target.UserName)
                    .InsertAsync(ProcessPreservationSeed.Hook("Survivor", null, null));
            }

            var act = () => harness.ImportAsync(target, PreservationHarness.Encrypt(wrapper));

            await act.Should().ThrowAsync<Exception>();

            await using var check = fx.GetDbContext();

            (await check.EntityAnalysisModel.CountAsync(w => w.Id == targetModel && w.Deleted == 0)).Should().Be(1,
                "the model delete and every insert of the failed import are rolled back together");

            (await check.ProcessHook.Where(w => w.Deleted == 0 && w.TenantRegistryId == target.Id).Select(s => s.Name)
                    .ToListAsync())
                .Should().Equal("Survivor");

            (await DefinitionsAsync(target.Id)).Should().BeEmpty();

            (await check.WorkingCalendar.CountAsync(w => w.Deleted == 0 && w.TenantRegistryId == target.Id)).Should()
                .Be(0);
        }

        [Fact]
        public async Task TheExportCarriesNoRuntimeProcessDataAsync()
        {
            var source = await SourceAsync("NrS");

            await using (var dbContext = fx.GetDbContext())
            {
                var version = await dbContext.ProcessDefinitionVersion.FirstAsync(w =>
                    w.StatusId == (byte)ProcessDefinitionVersionStatus.Approved
                    && dbContext.ProcessDefinition.Any(a => a.Id == w.ProcessDefinitionId
                                                            && a.TenantRegistryId == source.Tenant.Id
                                                            && a.KindId == 1));

                await dbContext.InsertAsync(new ProcessInstance
                {
                    Guid = Guid.NewGuid(),
                    TenantRegistryId = source.Tenant.Id,
                    DefinitionKey = ProcessPreservationSeed.ReviewKey,
                    DefinitionVersionId = version.Id,
                    BusinessKey = "runtime-secret-key",
                    DedupKey = Guid.NewGuid().ToString("N"),
                    StartedUser = source.Tenant.UserName,
                    CreatedDate = DateTime.UtcNow,
                    StateId = 1
                });
            }

            var json = await harness.SnapshotBodyAsync(source.Tenant, new PreservationSnapshotRequestDto
            {
                Name = "ZzTest runtime exclusion"
            });

            json.Should().NotContain("runtime-secret-key");
        }
    }
}