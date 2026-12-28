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
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Query.Models;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Fluxnova;
using Jube.Process.Fluxnova.Models;
using Jube.Process.Guard;
using Jube.Service.Exceptions.Repository.Case;
using Jube.Service.Process;
using Jube.Service.Process.Library;
using Jube.Service.Repository.ProcessTask;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using DtoValidationException = Jube.Service.Exceptions.Repository.Process.DtoValidationException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessLibraryAndOutcomeTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private static readonly ProcessDefinitionGuard guard =
            new(tools: Jube.Service.Process.Tools.ProcessToolRegistry.Default);

        [Fact]
        public void EveryLibraryProcessPassesTheDeploymentGuardAndUsesOnlyTheDecisionTopicsItNeeds()
        {
            ProcessLibrary.Definitions.Should().NotBeEmpty();

            foreach (var library in ProcessLibrary.Definitions)
            {
                var submission = library.Kind == ProcessDefinitionKind.Dmn
                    ? ProcessDocuments.DmnSubmission(library.Xml, library.Name)
                    : ProcessDocuments.Bpmn(library.Xml, library.Name);

                var result = guard.Inspect(submission);

                result.IsAccepted.Should()
                    .BeTrue($"{library.Key}: " + string.Join("; ", result.Findings.Select(f => f.Message)));
                result.Definition!.DefinitionKey.Should().Be(library.Key);
            }

            Topics(ProcessLibrary.DecisionTwoReviewsKey).Should().BeEquivalentTo(ProcessTopicCatalogue.DecisionApply,
                ProcessTopicCatalogue.DecisionReject, ProcessTopicCatalogue.DecisionExpire);
            Topics(ProcessLibrary.EscalateOnBreachKey).Should().BeEmpty("it is all human steps");
            Topics(ProcessLibrary.RequestInformationKey).Should().BeEmpty();

            guard.Inspect(ProcessDocuments.Bpmn(Xml(ProcessLibrary.TriageNewCaseKey))).Definition!.DecisionKeys
                .Should().Equal(ProcessLibrary.ReviewRoutingKey);

            var review = guard.Inspect(ProcessDocuments.Bpmn(ProcessLibrary.Definitions[0].Xml)).Definition!;

            review.Topics.Should().BeEquivalentTo(ProcessTopicCatalogue.DecisionApply,
                ProcessTopicCatalogue.DecisionReject, ProcessTopicCatalogue.DecisionExpire);
        }

        [Fact]
        public void ThePlatformHealthReviewUsesTheAgentAndEmailTopicsAndTheAgentIsOneThatExists()
        {
            Topics(ProcessLibrary.PlatformHealthReviewKey).Should().BeEquivalentTo(
                ProcessLibrary.PlatformHealthAgentTopic, NotifyStepExecutor.EmailTopic);

            Jube.AskJooby.Agents.Basic.AgentDefinitions.All.Should().ContainKey(
                ProcessLibrary.PlatformHealthAgentTopic["jube.agent.".Length..]);

            var policy = ProcessTaskPolicies.Parse(Xml(ProcessLibrary.PlatformHealthReviewKey))["review"];

            policy.Due.Should().Be(TimeSpan.FromMinutes(30));
            policy.Documentation.Should().Be("Read the evidence. Fix what you can, then say what you did.");
            policy.Outcomes.Select(o => (o.Key, o.NeedsReason)).Should().Equal(
                ("acknowledged", false), ("escalate", true), ("falsealarm", true));
        }

        [Fact]
        public async Task ALibraryProcessAddedLaterIsInstalledForATenantThatAlreadyHasTheLibraryAsync()
        {
            var world = await SeedAsync(bind: false);

            await using var work = Fixture.GetDbContext();
            var installer = new ProcessLibraryInstaller(work, guard, TestLog.NoOp);

            await installer.InstallTenantAsync(world.Tenant);

            await work.ProcessDefinitionVersion
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => work.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                            && d.TenantRegistryId == world.Tenant
                                                            && d.DefinitionKey ==
                                                            ProcessLibrary.PlatformHealthReviewKey))
                .DeleteAsync();
            await work.ProcessDefinition.Where(w => w.TenantRegistryId == world.Tenant
                                                    && w.DefinitionKey == ProcessLibrary.PlatformHealthReviewKey)
                .DeleteAsync();

            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(1);
        }

        [Fact]
        public async Task AnOldInstallerVersionIsUpgradedToANewApprovedOneAndTheOldIsSupersededAsync()
        {
            var world = await SeedAsync(bind: false);

            await using var work = Fixture.GetDbContext();
            var installer = new ProcessLibraryInstaller(work, guard, TestLog.NoOp);

            await installer.InstallTenantAsync(world.Tenant);
            await AgeAsync(work, world.Tenant, ProcessLibrary.EscalateOnBreachKey, null);

            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(1);
            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(0);

            var versions = await VersionsAsync(work, world.Tenant, ProcessLibrary.EscalateOnBreachKey);

            versions.Select(v => (v.VersionNumber, v.StatusId)).Should().Equal(
                (1, (byte)ProcessDefinitionVersionStatus.Superseded),
                (2, (byte)ProcessDefinitionVersionStatus.Approved));

            versions[1].SubmittedUser.Should().Be(ProcessLibraryInstaller.Installer);
            versions[1].DecisionReason.Should().StartWith(ProcessLibraryInstaller.InstalledReasonPrefix);
            versions[1].EngineDefinitionId.Should().BeNull("the catalogue reconciler deploys it");
        }

        [Fact]
        public async Task
            TheDocumentedBpmnOfEveryLibraryProcessInstallsAsTheNextVersionWithTheOldSupersededAndNoHooksDuplicatedAsync()
        {
            var world = await SeedAsync(bind: false);

            await using var work = Fixture.GetDbContext();
            var installer = new ProcessLibraryInstaller(work, guard, TestLog.NoOp);

            await installer.InstallTenantAsync(world.Tenant);

            var keys = ProcessLibrary.Definitions.Select(d => d.Key).ToList();

            foreach (var key in keys)
            {
                await AgeAsync(work, world.Tenant, key, null);
            }

            var hooksBefore = await work.ProcessHook.CountAsync(w => w.TenantRegistryId == world.Tenant);
            var bindingsBefore = await work.ProcessBinding.CountAsync(w => w.TenantRegistryId == world.Tenant);

            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(keys.Count);
            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(0);

            foreach (var library in ProcessLibrary.Definitions)
            {
                var versions = await VersionsAsync(work, world.Tenant, library.Key);

                versions.Select(v => (v.VersionNumber, v.StatusId)).Should().Equal(
                    (1, (byte)ProcessDefinitionVersionStatus.Superseded),
                    (2, (byte)ProcessDefinitionVersionStatus.Approved));
                versions[1].Content.Should().Be(library.Xml);
                versions[0].Content.Should().NotBeNullOrEmpty("the retired version is kept, not deleted");
            }

            // ReSharper disable once AccessToDisposedClosure
            (await work.ProcessDefinitionVersion.Where(w => work.ProcessDefinition.Any(d =>
                        d.Id == w.ProcessDefinitionId && d.TenantRegistryId == world.Tenant && d.Deleted != 0))
                    .CountAsync())
                .Should().Be(0);
            (await work.ProcessHook.CountAsync(w => w.TenantRegistryId == world.Tenant)).Should().Be(hooksBefore);
            (await work.ProcessBinding.CountAsync(w => w.TenantRegistryId == world.Tenant)).Should().Be(bindingsBefore);
        }

        [Fact]
        public async Task AVersionATenantEditedIsNeverReplacedByTheLibraryAsync()
        {
            var world = await SeedAsync(bind: false);

            await using var work = Fixture.GetDbContext();
            var installer = new ProcessLibraryInstaller(work, guard, TestLog.NoOp);

            await installer.InstallTenantAsync(world.Tenant);
            await AgeAsync(work, world.Tenant, ProcessLibrary.EscalateOnBreachKey, "A Tenant Author");

            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(0);
            (await VersionsAsync(work, world.Tenant, ProcessLibrary.EscalateOnBreachKey)).Should().ContainSingle();

            await AgeAsync(work, world.Tenant, ProcessLibrary.RequestInformationKey, null);
            await work.ProcessDefinitionVersion
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => work.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                            && d.TenantRegistryId == world.Tenant
                                                            && d.DefinitionKey == ProcessLibrary.RequestInformationKey))
                .Set(s => s.DecisionReason, "Approved by hand")
                .UpdateAsync();

            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(0);
        }

        [Fact]
        public async Task AVersionTheCatalogueSuspendedForTheGuardIsReplacedByANewApprovedOneAsync()
        {
            var world = await SeedAsync(bind: false);

            await using var work = Fixture.GetDbContext();
            var installer = new ProcessLibraryInstaller(work, guard, TestLog.NoOp);

            await installer.InstallTenantAsync(world.Tenant);
            await SuspendAsync(work, world.Tenant, ProcessLibrary.EscalateOnBreachKey,
                $"{ProcessCatalogueReconciler.GuardRefusalReasonPrefix} 1 (ElementNotAllowed).");

            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(1);
            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(0);

            var versions = await VersionsAsync(work, world.Tenant, ProcessLibrary.EscalateOnBreachKey);

            versions.Select(v => (v.VersionNumber, v.StatusId)).Should().Equal(
                (1, (byte)ProcessDefinitionVersionStatus.Suspended),
                (2, (byte)ProcessDefinitionVersionStatus.Approved));

            await SuspendAsync(work, world.Tenant, ProcessLibrary.RequestInformationKey,
                ProcessCatalogueReconciler.HashMismatchReason);

            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(1);
            (await VersionsAsync(work, world.Tenant, ProcessLibrary.RequestInformationKey)).Select(v => v.StatusId)
                .Should().Equal((byte)ProcessDefinitionVersionStatus.Suspended,
                    (byte)ProcessDefinitionVersionStatus.Approved);
        }

        [Fact]
        public async Task AVersionAPersonSuspendedIsNeverReplacedByTheLibraryAsync()
        {
            var world = await SeedAsync(bind: false);

            await using var work = Fixture.GetDbContext();
            var installer = new ProcessLibraryInstaller(work, guard, TestLog.NoOp);

            await installer.InstallTenantAsync(world.Tenant);
            await SuspendAsync(work, world.Tenant, ProcessLibrary.EscalateOnBreachKey, "Held back for an audit.");
            await SuspendAsync(work, world.Tenant, ProcessLibrary.RequestInformationKey,
                $"{ProcessCatalogueReconciler.GuardRefusalReasonPrefix} 1 (ElementNotAllowed).", "A Tenant Author");

            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(0);
            (await VersionsAsync(work, world.Tenant, ProcessLibrary.EscalateOnBreachKey)).Should().ContainSingle();
            (await VersionsAsync(work, world.Tenant, ProcessLibrary.RequestInformationKey)).Should().ContainSingle();
        }

        private static Task<int> SuspendAsync(Data.Context.DbContext work, int tenant, string key, string reason,
            string? submittedUser = null)
        {
            var query = work.ProcessDefinitionVersion
                .Where(w => work.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                            && d.TenantRegistryId == tenant && d.DefinitionKey == key))
                .Set(s => s.StatusId, (byte)ProcessDefinitionVersionStatus.Suspended)
                .Set(s => s.DecisionReason, reason);

            return submittedUser is null
                ? query.UpdateAsync()
                : query.Set(s => s.SubmittedUser, submittedUser).UpdateAsync();
        }

        private static Task<List<ProcessDefinitionVersion>> VersionsAsync(
            Data.Context.DbContext work, int tenant, string key)
        {
            return (from v in work.ProcessDefinitionVersion
                join d in work.ProcessDefinition on v.ProcessDefinitionId equals d.Id
                where d.TenantRegistryId == tenant && d.DefinitionKey == key
                orderby v.VersionNumber
                select v).ToListAsync();
        }

        private static Task<int> AgeAsync(Data.Context.DbContext work, int tenant, string key, string? submittedUser)
        {
            var query = work.ProcessDefinitionVersion
                .Where(w => work.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                            && d.TenantRegistryId == tenant && d.DefinitionKey == key))
                .Set(s => s.ContentHash, "old-library-hash");

            return submittedUser is null
                ? query.UpdateAsync()
                : query.Set(s => s.SubmittedUser, submittedUser).UpdateAsync();
        }

        private static string Xml(string key)
        {
            return ProcessLibrary.Definitions.Single(d => d.Key == key).Xml;
        }

        private static IReadOnlyList<string> Topics(string key)
        {
            return guard.Inspect(ProcessDocuments.Bpmn(Xml(key))).Definition!.Topics;
        }

        [Fact]
        public async Task TheLibraryIsInstalledOncePerTenantApprovedAndReadyToBindAsync()
        {
            var world = await SeedAsync(bind: false);

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessDefinitionVersion
                    // ReSharper disable once AccessToDisposedClosure
                    .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                     && d.TenantRegistryId == world.Tenant))
                    .DeleteAsync();
                await dbContext.ProcessDefinition.Where(w => w.TenantRegistryId == world.Tenant).DeleteAsync();
            }

            await using var work = Fixture.GetDbContext();
            var installer = new ProcessLibraryInstaller(work, guard, TestLog.NoOp);

            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(ProcessLibrary.Definitions.Count);
            (await installer.InstallTenantAsync(world.Tenant)).Should().Be(0, "installing again changes nothing");

            var version = await (from v in work.ProcessDefinitionVersion
                join d in work.ProcessDefinition on v.ProcessDefinitionId equals d.Id
                where d.TenantRegistryId == world.Tenant && d.DefinitionKey == ProcessLibrary.DecisionReviewKey
                select v).SingleAsync();

            version.StatusId.Should().Be((byte)ProcessDefinitionVersionStatus.Approved);
            version.VersionNumber.Should().Be(1);
            version.DecidedUser.Should().Be(ProcessLibraryInstaller.Installer);
            version.TopicsJson.Should().Contain(ProcessTopicCatalogue.DecisionApply);

            var bindings = await BindingServiceAsync(world.Administrator);

            (await bindings.SaveAsync(new ProcessBindingDto
            {
                EntityKind = (int)ProcessBindingEntityKind.Workflow,
                EntityGuid = world.WorkflowGuid,
                DefinitionKey = ProcessLibrary.DecisionReviewKey,
                Mode = 2,
                DecisionKindId = 1,
                Enabled = true
            })).DefinitionKey.Should().Be(ProcessLibrary.DecisionReviewKey);
        }

        [Fact]
        public async Task RenamingADemonstrationHookDoesNotBringTheOriginalBackAsync()
        {
            var world = await SeedAsync(bind: false);

            var anchors = new SeedAnchorsRow
            {
                TenantRegistryId = world.Tenant, CaseWorkflowId = world.WorkflowId,
                CaseWorkflowGuid = world.WorkflowGuid
            };

            await using var work = Fixture.GetDbContext();
            var installer = new ProcessLibraryInstaller(work, guard, TestLog.NoOp);

            await installer.InstallTenantAsync(world.Tenant, anchors);

            var hooks = await work.ProcessHook.Where(w => w.TenantRegistryId == world.Tenant).ToListAsync();

            hooks.Should().HaveCount(3);

            await work.ProcessHook.Where(w => w.Id == hooks[0].Id).Set(s => s.Name, "Renamed by the owner")
                .UpdateAsync();

            await installer.InstallTenantAsync(world.Tenant, anchors);

            var after = await work.ProcessHook.Where(w => w.TenantRegistryId == world.Tenant).ToListAsync();

            after.Should().HaveCount(3,
                "a hook is recognised by what it does, not by the name the owner may have changed");
            after.Single(h => h.Id == hooks[0].Id).Name.Should().Be("Renamed by the owner");
        }

        [Fact]
        public async Task OnlyTheDemonstrationWorkflowIsBoundAndOnlyTheCloseBindingIsSwitchedOnAsync()
        {
            var world = await SeedAsync(bind: false);
            var other = await SeedAsync(bind: false);

            var anchors = new SeedAnchorsRow
            {
                TenantRegistryId = world.Tenant, CaseWorkflowId = world.WorkflowId,
                CaseWorkflowGuid = world.WorkflowGuid
            };

            await using var work = Fixture.GetDbContext();
            var installer = new ProcessLibraryInstaller(work, guard, TestLog.NoOp);

            await installer.InstallTenantAsync(world.Tenant, anchors);
            await installer.InstallTenantAsync(world.Tenant, anchors);
            await installer.InstallTenantAsync(other.Tenant, anchors);

            var bound = await work.ProcessBinding.Where(w => w.TenantRegistryId == world.Tenant).ToListAsync();

            bound.Select(b => (int)b.DecisionKindId).Should().BeEquivalentTo(
                [1, 3, 4, 5], "close, reopen, hold release and hold refusal are bound");
            bound.Should().OnlyContain(b =>
                b.EntityGuid == world.WorkflowGuid && b.DefinitionKey == ProcessLibrary.DecisionReviewKey);
            bound.Where(b => b.DecisionKindId == (short)CaseDecisionKind.Close).Should().ContainSingle()
                .Which.Enabled.Should()
                .BeTrue("the close binding is on so that a prepared case can be taken through a review");
            bound.Where(b => b.DecisionKindId != (short)CaseDecisionKind.Close).Should()
                .OnlyContain(b => !b.Enabled, "every other library process does nothing until someone switches it on");
            bound.Should().OnlyContain(b => b.RequiredApprovers == 1 && b.AllowOutside);

            var hooks = await work.ProcessHook.Where(w => w.TenantRegistryId == world.Tenant).ToListAsync();

            hooks.Select(h => h.DefinitionKey).Should().BeEquivalentTo(ProcessLibrary.EscalateOnBreachKey,
                ProcessLibrary.TriageNewCaseKey, ProcessLibrary.RequestInformationKey);
            hooks.Should().OnlyContain(h => h.ScopeId == world.WorkflowId);
            hooks.Where(h => h.ModeId == (short)ProcessHookMode.Start).Should().OnlyContain(h => !h.Enabled);

            var reply = hooks.Single(h => h.ModeId == (short)ProcessHookMode.Correlate);

            reply.Enabled.Should().BeTrue("a reply only reaches a process that is already waiting for it");
            reply.MessageName.Should().Be(ProcessLibraryInstaller.InformationReceivedMessage);
            reply.EventKindId.Should().Be((short)ProcessEventKind.CaseNoteAdded);
            hooks.Select(h => (int)h.EventKindId).Should().BeEquivalentTo(
            [
                (int)ProcessEventKind.CaseChecklistBreached, (int)ProcessEventKind.CaseCreated,
                (int)ProcessEventKind.CaseNoteAdded
            ]);

            (await work.ProcessBinding.CountAsync(w => w.TenantRegistryId == other.Tenant)).Should().Be(0);
            (await work.ProcessHook.CountAsync(w => w.TenantRegistryId == other.Tenant)).Should().Be(0);

            (await work.CaseDecisionRequest.CountAsync(w => w.TenantRegistryId == world.Tenant)).Should().Be(0);
            await work.ProcessBinding.Where(w => w.TenantRegistryId == world.Tenant)
                .Set(s => s.Enabled, false).UpdateAsync();
            await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world));
            (await ReadCaseAsync(world)).ClosedStatusId.Should().Be(3, "a switched-off binding does not gate");
        }

        [Fact]
        public async Task ACompletionCarriesItsOutcomeAndReasonToTheProcessAndAnInvalidOutcomeIsRefusedAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await using var dbContext = Fixture.GetDbContext();

            var role = await (from u in dbContext.UserRegistry
                join r in dbContext.RoleRegistry on u.RoleRegistryGuid equals r.Guid
                where u.Name == world.Approver
                select r.Name).FirstAsync();

            engine.Tasks.Add((new ProcessTask("review-1", "Review the request", null, "review", "engine-1",
                new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null, DateTimeOffset.UtcNow), role));

            var service = await ProcessTaskService.CreateAsync(Track(Fixture.GetApplicationDbContext()), world.Approver,
                TestLog.NoOp,
                localizers, new Jube.Service.Reactivity.NullServiceChangeBus(), engine, new ProcessTenantMapper());

            var listed = (await service.ListAsync()).Should().ContainSingle().Subject;

            listed.DecisionRequestId.Should().Be(request.Id);
            listed.DecisionKind.Should().Be((int)CaseDecisionKind.Close);
            listed.CaseId.Should().Be(world.CaseId, "a decision task opens its case");
            listed.CaseKeyValue.Should().NotBeNullOrEmpty("a decision task names its case by key, not by number");

            foreach (var bad in new[] { "Reject", "reject now", "9x", new string('a', 40) })
            {
                (await Record.ExceptionAsync(() => service.CompleteAsync("review-1", null,
                        _ => throw new InvalidOperationException(), null, bad, null, CancellationToken.None)))
                    .Should().BeOfType<DtoValidationException>(bad);
            }

            (await Record.ExceptionAsync(() => service.CompleteAsync("review-1", null,
                _ => throw new InvalidOperationException(), null, "reject",
                new string('x', 1001), CancellationToken.None))).Should().BeOfType<DtoValidationException>();

            await service.CompleteAsync("review-1", null, _ => throw new InvalidOperationException(), null, "reject",
                "Needs the invoice", CancellationToken.None);

            var completed = engine.CompletedTasks.Should().ContainSingle().Subject;

            completed.Variables!["review_outcome"].Raw.Should().Be("reject");
            completed.Variables["review_reason"].Raw.Should().Be("Needs the invoice");
        }

        [Fact]
        public async Task ARejectStepWithNoReasonOfItsOwnUsesTheReviewersReasonAsync()
        {
            var world = await SeedAsync();
            var request = await RequestCloseAsync(world);

            await CompleteTaskAsync(world, request, world.Approver);

            var outcome = await DecideAsync(world, request, ProcessTopicCatalogue.DecisionReject,
                new Dictionary<string, ProcessVariable>
                    { ["review_reason"] = ProcessVariable.Text("Needs the invoice") });

            outcome.Kind.Should().Be(StepOutcomeKind.Completed);
            (await RequestsAsync(world)).Single().DecisionReason.Should().Be("Needs the invoice");
        }

        [FactIfEngine]
        public async Task TheLibraryProcessAppliesOnApprovalAndRejectsWithTheReviewersReasonOnARealEngineAsync()
        {
            var options = new FluxnovaOptions
            {
                BaseUri = new Uri(Environment.GetEnvironmentVariable(FactIfEngineAttribute.UrlVariable)!),
                Username = Environment.GetEnvironmentVariable(FactIfEngineAttribute.UserVariable) ?? "jubesvc",
                Password = Environment.GetEnvironmentVariable(FactIfEngineAttribute.PasswordVariable)!
            };

            using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            var client = new FluxnovaClient(http, options, TimeProvider.System);
            var real = new FluxnovaProcessEngine(client, new ProcessTenantMapper());
            var source = new FluxnovaExternalTaskSource(client, options);

            ProcessServiceRegistry.Register(real, new ProcessTenantMapper(), guard);

            foreach (var approve in new[] { true, false })
            {
                var world = await SeedAsync(bind: false);

                await using (var dbContext = Fixture.GetDbContext())
                {
                    await dbContext.ProcessDefinitionVersion
                        // ReSharper disable once AccessToDisposedClosure
                        .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                         && d.TenantRegistryId == world.Tenant))
                        .DeleteAsync();
                    await dbContext.ProcessDefinition.Where(w => w.TenantRegistryId == world.Tenant).DeleteAsync();
                }

                await using (var work = Fixture.GetDbContext())
                {
                    await new ProcessLibraryInstaller(work, guard, TestLog.NoOp).InstallTenantAsync(world.Tenant);
                }

                var inspected = guard.Inspect(ProcessDocuments.Bpmn(ProcessLibrary.Definitions[0].Xml, "Review",
                    world.Tenant));

                await real.DeployAsync(inspected.Definition!);

                await (await BindingServiceAsync(world.Administrator)).SaveAsync(new ProcessBindingDto
                {
                    EntityKind = (int)ProcessBindingEntityKind.Workflow,
                    EntityGuid = world.WorkflowGuid,
                    DefinitionKey = ProcessLibrary.DecisionReviewKey,
                    Mode = 2,
                    DecisionKindId = 1,
                    Enabled = true
                });

                (await Record.ExceptionAsync(async () =>
                        await (await CaseServiceAsync(world.Requester)).UpdateAsync(CloseModel(world))))
                    .Should().BeOfType<DecisionPendingException>();

                var request = (await RequestsAsync(world)).Single();
                var tenantId = new ProcessTenantMapper().ToEngineTenantId(world.Tenant);

                var task = (await real.ListTasksAsync(tenantId, [ProcessLibrary.ReviewerRole], world.CaseId.ToString(),
                    10)).Should().ContainSingle().Subject;

                await using (var dbContext = Fixture.GetDbContext())
                {
                    await dbContext.InsertAsync(new ProcessTaskCompletion
                    {
                        TenantRegistryId = world.Tenant,
                        EngineTaskId = task.Id,
                        ProcessInstanceId = task.ProcessInstanceId,
                        CompletedUser = world.Approver,
                        StartedDate = DateTime.UtcNow
                    });
                }

                var variables = new Dictionary<string, ProcessVariable>
                {
                    ["review_outcome"] = ProcessVariable.Text(approve ? "approve" : "reject")
                };

                if (!approve)
                {
                    variables["review_reason"] = ProcessVariable.Text("Needs the invoice");
                }

                await real.CompleteTaskAsync(task.Id, variables);

                var factory = () => Fixture.GetDbContext();

                var worker = new ProcessStepWorker(factory, source, new ProcessTenantMapper(),
                    new ProcessIdentityResolver(factory, TestLog.NoOp),
                    [
                        new DecisionStepExecutor(factory,
                            new Jube.Service.Agent.PageAgentToolBinder.ServiceAgentServiceProvider(TestLog.NoOp,
                                localizers, new Jube.Service.Reactivity.NullServiceChangeBus(), null,
                                TestDynamicEnvironment.Create(new Dictionary<string, string>
                                {
                                    ["ConnectionString"] = Fixture.ConnectionString
                                })), TestLog.NoOp)
                    ],
                    new Jube.Service.Process.Models.ProcessWorkerOptions { LongPoll = TimeSpan.FromMilliseconds(500) },
                    TestLog.NoOp);

                var wanted = approve ? CaseDecisionState.Applied : CaseDecisionState.Rejected;

                for (var attempt = 0;
                     attempt < 40
                     && (await RequestsAsync(world)).Single().StateId != (short)wanted;
                     attempt++)
                {
                    await worker.RunOnceAsync();
                    await Task.Delay(200);
                }

                var settled = (await RequestsAsync(world)).Single();

                settled.StateId.Should().Be((short)wanted);
                (await ReadCaseAsync(world)).ClosedStatusId.Should().Be((byte)(approve ? 3 : 0));

                if (!approve)
                {
                    settled.DecisionReason.Should().Be("Needs the invoice");
                }

                request.Id.Should().Be(settled.Id);
            }
        }

        [FactIfEngine]
        public async Task TheOtherLibraryProcessesDeployAndRunOnARealEngineAsync()
        {
            var (real, _, world) = await InstallAndDeployAsync();
            var tenantId = new ProcessTenantMapper().ToEngineTenantId(world.Tenant);

            await real.StartAsync(new StartProcessRequest(tenantId, ProcessLibrary.TriageNewCaseKey, "senior-case",
                new Dictionary<string, ProcessVariable> { ["priority"] = ProcessVariable.Integer(5) }));
            await real.StartAsync(new StartProcessRequest(tenantId, ProcessLibrary.TriageNewCaseKey, "standard-case",
                new Dictionary<string, ProcessVariable> { ["priority"] = ProcessVariable.Integer(1) }));

            (await OnlyTaskAsync("senior-case")).Should()
                .Be("Senior review", "the decision table routes priority 5 to senior");
            (await OnlyTaskAsync("standard-case")).Should().Be("Review");

            await real.StartAsync(new StartProcessRequest(tenantId, ProcessLibrary.EscalateOnBreachKey, "breach-case",
                new Dictionary<string, ProcessVariable>()));

            (await OnlyTaskAsync("breach-case")).Should().Be("Review the breach");

            await real.StartAsync(new StartProcessRequest(tenantId, ProcessLibrary.RequestInformationKey, "info-case",
                new Dictionary<string, ProcessVariable>()));

            var ask = (await real.ListTasksAsync(tenantId, [ProcessLibrary.ReviewerRole], "info-case", 10)).Single();

            ask.Name.Should().Be("Ask for the information");

            await real.CompleteTaskAsync(ask.Id, null);

            (await real.CorrelateMessageAsync(tenantId, "information-received", "info-case", null)).Should().BeTrue();
            (await OnlyTaskAsync("info-case")).Should().Be("Review the reply");

            return;

            async Task<string> OnlyTaskAsync(string businessKey)
            {
                return (await real.ListTasksAsync(tenantId, [ProcessLibrary.ReviewerRole], businessKey, 10))
                    .Should().ContainSingle().Subject.Name;
            }
        }

        [FactIfEngine]
        public async Task TwoReviewsApplyOnlyWhenTwoDifferentPeopleApprovedAsync()
        {
            var (real, source, world) = await InstallAndDeployAsync();

            foreach (var distinct in new[] { true, false })
            {
                var round = await SeedAsync(bind: false);

                await using (var work = Fixture.GetDbContext())
                {
                    await new ProcessLibraryInstaller(work, guard, TestLog.NoOp).InstallTenantAsync(round.Tenant);
                }

                foreach (var library in ProcessLibrary.Definitions)
                {
                    await real.DeployAsync(guard.Inspect(library.Kind == ProcessDefinitionKind.Dmn
                        ? ProcessDocuments.DmnSubmission(library.Xml, library.Name, round.Tenant)
                        : ProcessDocuments.Bpmn(library.Xml, library.Name, round.Tenant)).Definition!);
                }

                await (await BindingServiceAsync(round.Administrator)).SaveAsync(new ProcessBindingDto
                {
                    EntityKind = (int)ProcessBindingEntityKind.Workflow,
                    EntityGuid = round.WorkflowGuid,
                    DefinitionKey = ProcessLibrary.DecisionTwoReviewsKey,
                    Mode = 2,
                    DecisionKindId = 1,
                    Enabled = true,
                    RequiredApprovers = 2
                });

                (await Record.ExceptionAsync(async () =>
                        await (await CaseServiceAsync(round.Requester)).UpdateAsync(CloseModel(round))))
                    .Should().BeOfType<DecisionPendingException>();

                var tenantId = new ProcessTenantMapper().ToEngineTenantId(round.Tenant);
                var first = (await real.ListTasksAsync(tenantId, [ProcessLibrary.ReviewerRole], round.CaseId.ToString(),
                        10))
                    .Should().ContainSingle().Subject;

                first.Name.Should().Be("First review");

                await FinishReviewAsync(real, round, first, round.Approver);

                var second =
                    (await real.ListTasksAsync(tenantId, [ProcessLibrary.ReviewerRole], round.CaseId.ToString(), 10))
                    .Should().ContainSingle().Subject;

                second.Name.Should().Be("Second review");

                await FinishReviewAsync(real, round, second, distinct ? round.Administrator : round.Approver);

                var wanted = distinct ? CaseDecisionState.Applied : CaseDecisionState.Rejected;

                await RunWorkerUntilAsync(source, async () =>
                    (await RequestsAsync(round)).Single().StateId == (short)wanted);

                (await ReadCaseAsync(round)).ClosedStatusId.Should().Be((byte)(distinct ? 3 : 0),
                    distinct
                        ? "two different approvers"
                        : "one person approved twice, so apply fell short and the request was rejected");
            }

            world.Should().NotBeNull();
        }

        private async Task FinishReviewAsync(
            FluxnovaProcessEngine real, GovernedDecisionWorld round, ProcessTask task,
            string user)
        {
            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.InsertAsync(new ProcessTaskCompletion
                {
                    TenantRegistryId = round.Tenant,
                    EngineTaskId = task.Id,
                    ProcessInstanceId = task.ProcessInstanceId,
                    CompletedUser = user,
                    StartedDate = DateTime.UtcNow
                });
            }

            await real.CompleteTaskAsync(task.Id, new Dictionary<string, ProcessVariable>
            {
                [$"{task.TaskDefinitionKey}_outcome"] = ProcessVariable.Text("approve")
            });
        }

        private async Task RunWorkerUntilAsync(FluxnovaExternalTaskSource source, Func<Task<bool>> done)
        {
            var factory = () => Fixture.GetDbContext();

            var worker = new ProcessStepWorker(factory, source, new ProcessTenantMapper(),
                new ProcessIdentityResolver(factory, TestLog.NoOp),
                [
                    new DecisionStepExecutor(factory,
                        new Jube.Service.Agent.PageAgentToolBinder.ServiceAgentServiceProvider(TestLog.NoOp, localizers,
                            new Jube.Service.Reactivity.NullServiceChangeBus(), null,
                            TestDynamicEnvironment.Create(new Dictionary<string, string>
                            {
                                ["ConnectionString"] = Fixture.ConnectionString
                            })), TestLog.NoOp)
                ],
                new Jube.Service.Process.Models.ProcessWorkerOptions { LongPoll = TimeSpan.FromMilliseconds(500) },
                TestLog.NoOp);

            for (var attempt = 0; attempt < 40 && !await done(); attempt++)
            {
                await worker.RunOnceAsync();
                await Task.Delay(200);
            }

            (await done()).Should().BeTrue("the worker should have handled the step");
        }

        private async Task<(FluxnovaProcessEngine Real, FluxnovaExternalTaskSource Source, GovernedDecisionWorld World)>
            InstallAndDeployAsync()
        {
            var options = new FluxnovaOptions
            {
                BaseUri = new Uri(Environment.GetEnvironmentVariable(FactIfEngineAttribute.UrlVariable)!),
                Username = Environment.GetEnvironmentVariable(FactIfEngineAttribute.UserVariable) ?? "jubesvc",
                Password = Environment.GetEnvironmentVariable(FactIfEngineAttribute.PasswordVariable)!
            };

            // codeql[cs/local-not-disposed]
            var client = new FluxnovaClient(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }, options,
                TimeProvider.System);
            var real = new FluxnovaProcessEngine(client, new ProcessTenantMapper());

            ProcessServiceRegistry.Register(real, new ProcessTenantMapper(), guard);

            var world = await SeedAsync(bind: false);

            await using (var work = Fixture.GetDbContext())
            {
                await new ProcessLibraryInstaller(work, guard, TestLog.NoOp).InstallTenantAsync(world.Tenant);
            }

            foreach (var library in ProcessLibrary.Definitions)
            {
                await real.DeployAsync(guard.Inspect(library.Kind == ProcessDefinitionKind.Dmn
                    ? ProcessDocuments.DmnSubmission(library.Xml, library.Name, world.Tenant)
                    : ProcessDocuments.Bpmn(library.Xml, library.Name, world.Tenant)).Definition!);
            }

            return (real, new FluxnovaExternalTaskSource(client, options), world);
        }
    }
}