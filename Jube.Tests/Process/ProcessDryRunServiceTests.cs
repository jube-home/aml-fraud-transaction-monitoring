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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Dto.Repository.ProcessBacktest;
using Jube.Dto.Repository.ProcessDryRun;
using Jube.Process.Guard;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Process.Library;
using Jube.Service.Process.Tools;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessBacktest;
using Jube.Service.Repository.ProcessDryRun;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessDryRunServiceTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private static readonly ProcessDefinitionGuard guard = new(tools: ProcessToolRegistry.Default);

        private static readonly string review = ProcessDocuments.Process(
            "<bpmn:startEvent id=\"s\" name=\"Start\"/>"
            + "<bpmn:userTask id=\"review\" name=\"Review\" camunda:candidateGroups=\"Reviewers\"><bpmn:documentation>Read the case.</bpmn:documentation>"
            + "<bpmn:extensionElements><camunda:properties><camunda:property name=\"jube.outcomes\" value=\"approve:Approve|reject:Reject\"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>"
            + "<bpmn:exclusiveGateway id=\"g\" name=\"Rejected?\" default=\"toOk\"/>"
            + "<bpmn:endEvent id=\"okEnd\" name=\"Approved\"/><bpmn:endEvent id=\"noEnd\" name=\"Rejected\"/>"
            + "<bpmn:sequenceFlow id=\"a\" sourceRef=\"s\" targetRef=\"review\"/><bpmn:sequenceFlow id=\"b\" sourceRef=\"review\" targetRef=\"g\"/>"
            + "<bpmn:sequenceFlow id=\"toNo\" name=\"Rejected\" sourceRef=\"g\" targetRef=\"noEnd\"><bpmn:conditionExpression xsi:type=\"bpmn:tFormalExpression\">review_outcome eq 'reject'</bpmn:conditionExpression></bpmn:sequenceFlow>"
            + "<bpmn:sequenceFlow id=\"toOk\" name=\"Approved\" sourceRef=\"g\" targetRef=\"okEnd\"/>");

        private static readonly string byPriority = ProcessDocuments.Process(
            "<bpmn:startEvent id=\"s\"/><bpmn:exclusiveGateway id=\"g\" name=\"Priority?\" default=\"toLow\"/>"
            + "<bpmn:endEvent id=\"high\" name=\"High\"/><bpmn:endEvent id=\"low\" name=\"Low\"/><bpmn:endEvent id=\"never\" name=\"Never\"/>"
            + "<bpmn:sequenceFlow id=\"a\" sourceRef=\"s\" targetRef=\"g\"/>"
            + "<bpmn:sequenceFlow id=\"toHigh\" name=\"High\" sourceRef=\"g\" targetRef=\"high\"><bpmn:conditionExpression xsi:type=\"bpmn:tFormalExpression\">priority ge 3</bpmn:conditionExpression></bpmn:sequenceFlow>"
            + "<bpmn:sequenceFlow id=\"toLow\" name=\"Low\" sourceRef=\"g\" targetRef=\"low\"/>"
            + "<bpmn:sequenceFlow id=\"toNever\" name=\"Impossible\" sourceRef=\"g\" targetRef=\"never\"><bpmn:conditionExpression xsi:type=\"bpmn:tFormalExpression\">priority ge 99</bpmn:conditionExpression></bpmn:sequenceFlow>");

        private Task<ProcessDryRunService> DryRunAsync(string? user)
        {
            return ProcessDryRunService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), guard, null);
        }

        private Task<ProcessBacktestService> BacktestAsync(string? user)
        {
            return ProcessBacktestService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), guard, null);
        }

        private static ProcessDryRunRequestDto Request(string content, params (string Name, string Value)[] choices)
        {
            return new ProcessDryRunRequestDto(content, [],
                [.. choices.Select(c => new ProcessDryRunPairDto(c.Name, c.Value))], [], []);
        }

        private async Task<string> AuthorWithCasesAsync(GovernedDecisionWorld world)
        {
            var (author, role) = await SeedUserAsync(world.Tenant, null, 81);

            await using var dbContext = Fixture.GetDbContext();

            await dbContext.InsertAsync(new CaseWorkflowRole
            {
                Guid = Guid.NewGuid(),
                CaseWorkflowGuid = world.WorkflowGuid,
                RoleRegistryGuid = role,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new CaseWorkflowStatusRole
            {
                Guid = Guid.NewGuid(),
                CaseWorkflowStatusGuid = world.StatusGuid,
                RoleRegistryGuid = role,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            return author;
        }

        private async Task AddCaseAsync(GovernedDecisionWorld world, Guid statusGuid, DateTime created)
        {
            await using var dbContext = Fixture.GetDbContext();

            var id = await dbContext.InsertWithInt32IdentityAsync(new Jube.Data.Poco.Case
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                CaseWorkflowGuid = world.WorkflowGuid,
                CaseWorkflowStatusGuid = statusGuid,
                CreatedDate = created,
                Locked = 0,
                ClosedStatusId = 0,
                CaseKey = "AccountId",
                CaseKeyValue = $"{DatabaseFixture.Prefix}Bt{Guid.NewGuid():N}",
                Diary = 0,
                Rating = 0,
                LastClosedStatus = 0,
                Json = "{}"
            });

            caseIds.Add(id);
        }

        private async Task<Guid> AddStatusAsync(GovernedDecisionWorld world, string name, byte priority, string role)
        {
            await using var dbContext = Fixture.GetDbContext();

            var guid = Guid.NewGuid();

            statusIds.Add(await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowStatus
            {
                Guid = guid,
                CaseWorkflowId = world.WorkflowId,
                Name = name,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Priority = priority,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            }));

            var roleGuid = await dbContext.UserRegistry.Where(w => w.Name == role).Select(s => s.RoleRegistryGuid)
                .FirstAsync();

            await dbContext.InsertAsync(new CaseWorkflowStatusRole
            {
                Guid = Guid.NewGuid(),
                CaseWorkflowStatusGuid = guid,
                RoleRegistryGuid = roleGuid,
                Deleted = 0,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            return guid;
        }

        [Fact]
        public async Task ADryRunNeedsThePermissionToAuthorProcessesAndAnAuthenticatedUserAsync()
        {
            var world = await SeedAsync(false);
            var (author, _) = await SeedUserAsync(world.Tenant, null, 81);

            (await (await DryRunAsync(author)).RunAsync(Request(review))).Ran.Should().BeTrue();

            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await DryRunAsync(world.NoPermission)).RunAsync(Request(review)));
            await Assert.ThrowsAsync<NotAuthenticatedException>(async () => await DryRunAsync(null));
            await Assert.ThrowsAsync<NotAuthenticatedException>(async () =>
                await DryRunAsync("nobody-" + Guid.NewGuid()));
        }

        [Fact]
        public async Task ADryRunWalksTheDraftAndReportsTheStepsOutcomeAndWhatWasNotReachedAsync()
        {
            var world = await SeedAsync(false);
            var (author, _) = await SeedUserAsync(world.Tenant, null, 81);

            var service = await DryRunAsync(author);

            var approved = await service.RunAsync(Request(review));

            approved.Ran.Should().BeTrue();
            approved.Completed.Should().BeTrue();
            approved.Outcome.Should().Be("Approved");
            approved.Steps.Select(s => s.ElementId).Should().Equal("s", "review", "g", "okEnd");
            approved.Unreached.Select(u => u.ElementId).Should().Equal("noEnd");
            approved.Decisions.Single().Options.Select(o => o.Key).Should().Equal("approve", "reject");

            var rejected = await service.RunAsync(Request(review, ("review", "reject")));

            rejected.Outcome.Should().Be("Rejected");
            rejected.FlowsTaken.Should().Equal("a", "b", "toNo");
        }

        [Fact]
        public async Task TheGuardRunsFirstAndItsFindingsAreReturnedInsteadOfAWalkAsync()
        {
            var world = await SeedAsync(false);
            var (author, _) = await SeedUserAsync(world.Tenant, null, 81);

            var result = await (await DryRunAsync(author)).RunAsync(Request(ProcessDocuments.Process(
                "<bpmn:startEvent id=\"s\"/><bpmn:scriptTask id=\"t\" scriptFormat=\"groovy\"><bpmn:script>1</bpmn:script></bpmn:scriptTask>")));

            result.Ran.Should().BeFalse();
            result.Findings.Should().Contain(f => f.Code == "ElementNotAllowed" && !f.IsWarning);
            result.Steps.Should().BeEmpty();

            (await (await DryRunAsync(author)).RunAsync(Request("not xml"))).Findings.Should().NotBeEmpty();
            (await (await DryRunAsync(author)).RunAsync(Request(string.Empty))).Ran.Should().BeFalse();
        }

        [Fact]
        public async Task RequestsOverTheLimitsOrWithBadValuesAreRefusedWithoutRunningAnythingAsync()
        {
            var world = await SeedAsync(false);
            var (author, _) = await SeedUserAsync(world.Tenant, null, 81);
            var service = await DryRunAsync(author);

            var pairs = Enumerable.Range(0, 51).Select(i => new ProcessDryRunPairDto($"v{i}", "1")).ToList();

            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await service.RunAsync(new ProcessDryRunRequestDto(review, pairs, [], [], [])));
            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await service.RunAsync(new ProcessDryRunRequestDto(review, [new ProcessDryRunPairDto("bad name", "1")],
                    [], [], [])));
            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await service.RunAsync(new ProcessDryRunRequestDto(review,
                    [new ProcessDryRunPairDto("a", new string('x', 1_001))], [], [], [])));
            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await service.RunAsync(new ProcessDryRunRequestDto(review, [], [],
                    [new ProcessDryRunPairDto("t", "{bad")], [])));
            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await service.RunAsync(new ProcessDryRunRequestDto(review, [], [],
                    [new ProcessDryRunPairDto("t", new string(' ', 20_001))], [])));
            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await service.RunAsync(new ProcessDryRunRequestDto(review, [], [new ProcessDryRunPairDto("", "x")], [],
                    [])));
            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await service.RunAsync(new ProcessDryRunRequestDto(review, [], [], [], [new string('x', 300)])));
        }

        [Fact]
        public async Task StartVariablesAreTypedFromTheirTextAsync()
        {
            var world = await SeedAsync(false);
            var (author, _) = await SeedUserAsync(world.Tenant, null, 81);

            var result = await (await DryRunAsync(author)).RunAsync(new ProcessDryRunRequestDto(byPriority,
            [
                new ProcessDryRunPairDto("priority", "4"), new ProcessDryRunPairDto("flag", "true"),
                new ProcessDryRunPairDto("note", "hello")
            ], [], [], []));

            result.Outcome.Should().Be("High");
            result.Variables.Should().Contain(v => v.Name == "flag" && v.Value == "true")
                .And.Contain(v => v.Name == "note" && v.Value == "hello");
        }

        [Fact]
        public async Task ADryRunOfEveryLibraryDiagramTouchesNeitherTheEngineNorTheTablesAsync()
        {
            var world = await SeedAsync(false);
            var (author, _) = await SeedUserAsync(world.Tenant, null, 81);

            engine.StartFailure = new InvalidOperationException("the engine must not be started by a dry run");
            engine.FindFailure = new InvalidOperationException("the engine must not be queried by a dry run");

            var before = await CountsAsync();
            var service = await DryRunAsync(author);

            foreach (var definition in ProcessLibrary.Definitions.Where(d =>
                         d.Kind == Jube.Process.Abstractions.Models.ProcessDefinitionKind.Bpmn))
            {
                var result = await service.RunAsync(Request(definition.Xml));

                result.Ran.Should()
                    .BeTrue(definition.Key + ": " + string.Join("; ", result.Findings.Select(f => f.Message)));
                result.Completed.Should().BeTrue(definition.Key);
            }

            engine.Starts.Should().BeEmpty();
            engine.Correlations.Should().BeEmpty();
            engine.Instances.Should().BeEmpty();
            (await CountsAsync()).Should().Equal(before);
        }

        private async Task<List<int>> CountsAsync()
        {
            await using var dbContext = Fixture.GetDbContext();

            return
            [
                await dbContext.ProcessInstance.CountAsync(),
                await dbContext.ProcessStepLedger.CountAsync(),
                await dbContext.ProcessOutbox.CountAsync(),
                await dbContext.ProcessEmission.CountAsync(),
                await dbContext.ProcessTaskEmail.CountAsync(),
                await dbContext.ProcessTaskCompletion.CountAsync(),
                await dbContext.ProcessDefinition.CountAsync(),
                await dbContext.ProcessDefinitionVersion.CountAsync(),
                await dbContext.CaseEvent.CountAsync(),
                await dbContext.Case.CountAsync()
            ];
        }

        [Fact]
        public async Task ABacktestAggregatesOutcomesBranchesAndWhatNoCaseReachedAsync()
        {
            var world = await SeedAsync(false);
            var author = await AuthorWithCasesAsync(world);
            var low = await AddStatusAsync(world, "Quiet", 1, author);

            await AddCaseAsync(world, low, DateTime.UtcNow.AddMinutes(-1));
            await AddCaseAsync(world, low, DateTime.UtcNow.AddMinutes(-2));

            for (var i = 0; i < 4; i++)
            {
                await AddCaseAsync(world, world.StatusGuid, DateTime.UtcNow.AddMinutes(-3 - i));
            }

            var result = await (await BacktestAsync(author)).RunAsync(new ProcessBacktestRequestDto(byPriority,
                world.WorkflowGuid, null, 100, null, null, [], []));

            result.Ran.Should().BeTrue();
            result.Sampled.Should().Be(7);
            result.Completed.Should().Be(7);
            result.Stopped.Should().Be(0);
            result.Outcomes.Select(o => (o.Name, o.Count)).Should().Equal(("High", 5), ("Low", 2));
            result.Branches.Select(b => (b.FlowId, b.Count)).Should()
                .Equal(("toHigh", 5), ("toLow", 2), ("toNever", 0));
            result.Branches[0].FromName.Should().Be("Priority?");
            result.NeverReached.Select(n => n.ElementId).Should().Equal("never");
            result.StoppedCases.Should().BeEmpty();
        }

        [Fact]
        public async Task ABacktestHonoursTheStatusFilterSampleSizeAndDateRangeAsync()
        {
            var world = await SeedAsync(false);
            var author = await AuthorWithCasesAsync(world);
            var low = await AddStatusAsync(world, "Quiet", 1, author);

            await AddCaseAsync(world, low, DateTime.UtcNow.AddDays(-30));
            await AddCaseAsync(world, low, DateTime.UtcNow.AddDays(-20));
            await AddCaseAsync(world, low, DateTime.UtcNow.AddDays(-10));

            var service = await BacktestAsync(author);

            (await service.RunAsync(new ProcessBacktestRequestDto(byPriority, null, low, 100, null, null, [], [])))
                .Sampled.Should().Be(3);
            (await service.RunAsync(new ProcessBacktestRequestDto(byPriority, null, low, 2, null, null, [], [])))
                .Sampled.Should().Be(2);
            (await service.RunAsync(new ProcessBacktestRequestDto(byPriority, null, low, 100,
                    DateTime.UtcNow.AddDays(-25), DateTime.UtcNow.AddDays(-15), [], [])))
                .Sampled.Should().Be(1);
            (await service.RunAsync(new ProcessBacktestRequestDto(byPriority, null, Guid.NewGuid(), 100, null, null, [],
                    [])))
                .Sampled.Should().Be(0);
        }

        [Fact]
        public async Task ABacktestStopsWhereAWalkCannotContinueAndListsTheCasesAndTheReasonAsync()
        {
            var world = await SeedAsync(false);
            var author = await AuthorWithCasesAsync(world);

            for (var i = 0; i < 3; i++)
            {
                await AddCaseAsync(world, world.StatusGuid, DateTime.UtcNow.AddMinutes(-i));
            }

            var unknown = byPriority.Replace("priority ge 3", "value6 eq 1");

            var result = await (await BacktestAsync(author)).RunAsync(PlainRequest(unknown, world));

            result.Ran.Should().BeTrue();
            result.Sampled.Should().Be(4);
            result.Completed.Should().Be(0);
            result.Stopped.Should().Be(4);
            result.StoppedCases.Should().HaveCount(4).And.OnlyContain(c => c.Code == "ConditionNotEvaluated"
                                                                           && c.ElementId == "g" &&
                                                                           c.Message.Contains("value6"));
        }

        [Fact]
        public async Task ABacktestDefaultsEveryPersonStepToItsFirstChoiceAndWeightsSteerThemRepeatablyAsync()
        {
            var world = await SeedAsync(false);
            var author = await AuthorWithCasesAsync(world);

            for (var i = 0; i < 8; i++)
            {
                await AddCaseAsync(world, world.StatusGuid, DateTime.UtcNow.AddMinutes(-i));
            }

            var service = await BacktestAsync(author);

            var plain = await service.RunAsync(new ProcessBacktestRequestDto(review, world.WorkflowGuid, null, 100,
                null, null, [], []));

            plain.Outcomes.Should().ContainSingle().Which.Name.Should().Be("Approved");

            ProcessBacktestWeightDto[] weights =
            [
                new("review", "approve", 1), new("review", "reject", 1)
            ];

            var weighted = await service.RunAsync(new ProcessBacktestRequestDto(review, world.WorkflowGuid, null, 100,
                null, null, [], weights));
            var again = await service.RunAsync(new ProcessBacktestRequestDto(review, world.WorkflowGuid, null, 100,
                null, null, [], weights));

            weighted.Outcomes.Should().HaveCount(2);
            weighted.Outcomes.Sum(o => o.Count).Should().Be(9);
            again.Outcomes.Select(o => (o.Name, o.Count)).Should()
                .Equal(weighted.Outcomes.Select(o => (o.Name, o.Count)));
            weighted.Branches.Single(b => b.FlowId == "toNo").Count.Should()
                .Be(weighted.Outcomes.Single(o => o.Name == "Rejected").Count);

            var offered = await service.RunAsync(new ProcessBacktestRequestDto(review, world.WorkflowGuid, null, 100,
                null, null, [],
                [new ProcessBacktestWeightDto("review", "maybe", 1)]));

            offered.Stopped.Should().Be(9);
            offered.StoppedCases.Should().OnlyContain(c => c.Code == "ChoiceNotOffered");
        }

        [Fact]
        public async Task ABacktestOnlyReadsCasesOfTheUsersTenantAndWorkflowRolesAsync()
        {
            var world = await SeedAsync(false);
            var other = await SeedAsync(false);
            var author = await AuthorWithCasesAsync(world);
            var (outsider, _) = await SeedUserAsync(world.Tenant, null, 81);

            await AddCaseAsync(world, world.StatusGuid, DateTime.UtcNow);
            await AddCaseAsync(other, other.StatusGuid, DateTime.UtcNow);

            var mine = await (await BacktestAsync(author)).RunAsync(
                new ProcessBacktestRequestDto(byPriority, null, null, 500, null, null, [], []));

            mine.Sampled.Should().Be(2);

            (await (await BacktestAsync(author)).RunAsync(new ProcessBacktestRequestDto(byPriority, other.WorkflowGuid,
                    null, 500, null, null, [], [])))
                .Sampled.Should().Be(0);

            (await (await BacktestAsync(outsider)).RunAsync(
                    new ProcessBacktestRequestDto(byPriority, world.WorkflowGuid, null, 500, null, null, [], [])))
                .Sampled.Should().Be(0);
        }

        [Fact]
        public async Task ABacktestNeedsThePermissionValidSettingsAndAGuardAcceptedDraftAsync()
        {
            var world = await SeedAsync(false);
            var author = await AuthorWithCasesAsync(world);
            var service = await BacktestAsync(author);

            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await BacktestAsync(world.NoPermission)).RunAsync(
                    new ProcessBacktestRequestDto(byPriority, null, null, 10, null, null, [], [])));
            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await BacktestAsync(world.NoPermission)).ScopesAsync());
            await Assert.ThrowsAsync<NotAuthenticatedException>(async () => await BacktestAsync(null));

            foreach (var size in new[] { 0, -1, 501 })
            {
                await Assert.ThrowsAsync<DtoValidationException>(async () =>
                    await service.RunAsync(new ProcessBacktestRequestDto(byPriority, null, null, size, null, null, [],
                        [])));
            }

            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await service.RunAsync(new ProcessBacktestRequestDto(byPriority, null, null, 10, DateTime.UtcNow,
                    DateTime.UtcNow.AddDays(-1), [], [])));
            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await service.RunAsync(new ProcessBacktestRequestDto(byPriority, null, null, 10, null, null, [],
                    [new ProcessBacktestWeightDto("review", "approve", -1)])));

            var refused =
                await service.RunAsync(new ProcessBacktestRequestDto("not xml", null, null, 10, null, null, [], []));

            refused.Ran.Should().BeFalse();
            refused.Findings.Should().NotBeEmpty();
        }

        [Fact]
        public async Task TheScopesListOnlyTheWorkflowsAndStatusesTheUsersRoleMayOpenAsync()
        {
            var world = await SeedAsync(false);
            var author = await AuthorWithCasesAsync(world);
            var (outsider, _) = await SeedUserAsync(world.Tenant, null, 81);

            var scopes = await (await BacktestAsync(author)).ScopesAsync();

            scopes.Should().ContainSingle(w => w.Guid == world.WorkflowGuid)
                .Which.Statuses.Should().Contain(s => s.Guid == world.StatusGuid && s.Name == "Open");

            (await (await BacktestAsync(outsider)).ScopesAsync()).Should()
                .NotContain(w => w.Guid == world.WorkflowGuid);
        }

        private static ProcessBacktestRequestDto PlainRequest(string content, GovernedDecisionWorld world)
        {
            return new ProcessBacktestRequestDto(content, world.WorkflowGuid, null, 100, null, null, [], []);
        }
    }
}