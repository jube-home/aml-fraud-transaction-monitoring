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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Dto.Repository.ProcessDecisionLog;
using Jube.Process;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessDecisionLog;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using ForbiddenException = Jube.Service.Exceptions.Repository.Process.ForbiddenException;
using NotFoundException = Jube.Service.Exceptions.Repository.Process.NotFoundException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessDecisionLogTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private readonly ProcessTenantMapper mapper = new();

        private ProcessDecisionCollector Collector()
        {
            return new ProcessDecisionCollector(Track(Fixture.GetApplicationDbContext()), engine, mapper, TestLog.NoOp);
        }

        private DecisionEvaluation History(GovernedDecisionWorld world, string id, string? engineInstance, DateTimeOffset? at = null,
            string key = "review_routing")
        {
            var evaluation = new DecisionEvaluation(id, key, 3, mapper.ToEngineTenantId(world.Tenant), engineInstance,
                engineInstance is null ? null : "route", at ?? DateTimeOffset.UtcNow.AddSeconds(-30), null,
                [new DecisionInput("score", "Long", "812")],
                [new DecisionOutput("rule-a", "queue", "String", "senior"), new DecisionOutput("rule-a", "band", "String", "high")]);

            engine.DecisionHistory.Add(evaluation);

            return evaluation;
        }

        private async Task<(long Id, string EngineInstance)> InstanceAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            var version = await (from v in dbContext.ProcessDefinitionVersion
                                 join d in dbContext.ProcessDefinition on v.ProcessDefinitionId equals d.Id
                                 where d.TenantRegistryId == world.Tenant && d.DefinitionKey == ProcessKey
                                 select v.Id).FirstAsync();

            var engineInstance = $"dl-{Guid.NewGuid():N}";

            var id = await dbContext.InsertWithInt64IdentityAsync(new ProcessInstance
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = world.Tenant,
                DefinitionKey = ProcessKey,
                DefinitionVersionId = version,
                BusinessKey = world.CaseId.ToString(),
                DedupKey = $"dl:{Guid.NewGuid():N}",
                EngineInstanceId = engineInstance,
                StartedUser = world.Requester,
                RunAsUser = world.Administrator,
                CreatedDate = DateTime.UtcNow,
                StateId = 1,
                WaitingOnKindId = 5,
                MirroredDate = DateTime.UtcNow
            });

            return (id, engineInstance);
        }

        private async Task<ProcessDecisionLog[]> RowsAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await dbContext.ProcessDecisionLog.Where(w => w.TenantRegistryId == world.Tenant)
                .OrderBy(o => o.Id).ToArrayAsync();
        }

        private Task<ProcessDecisionLogService> ServiceAsync(string user)
        {
            return ProcessDecisionLogService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus());
        }

        [Fact]
        public async Task ADecisionEvaluatedByAProcessIsLoggedForTheCaseAndTheEnginesCopyIsDeletedAsync()
        {
            var world = await SeedAsync(bind: false);
            var instance = await InstanceAsync(world);

            History(world, "dec-1", instance.EngineInstance);

            (await Collector().SweepOnceAsync()).Should().Be(1);

            var rows = await RowsAsync(world);

            rows.Should().ContainSingle();
            rows[0].CaseId.Should().Be(world.CaseId);
            rows[0].ProcessInstanceId.Should().Be(instance.Id);
            rows[0].StepKey.Should().Be("route");
            rows[0].DecisionKey.Should().Be("review_routing");
            rows[0].DefinitionVersion.Should().Be(3);
            rows[0].EvaluatedUser.Should().Be(world.Administrator);
            rows[0].InputsJson.Should().Contain("812");
            rows[0].OutputsJson.Should().Contain("senior");
            rows[0].MatchedRuleIdsJson.Should().Contain("rule-a");
            rows[0].EngineDeletedDate.Should().NotBeNull();
            engine.DecisionHistory.Should().BeEmpty();
            engine.DeletedDecisionHistory.Should().Equal("dec-1");
        }

        [Fact]
        public async Task AnEvaluationIsNeverLoggedTwiceAsync()
        {
            var world = await SeedAsync(bind: false);
            var instance = await InstanceAsync(world);

            var evaluation = History(world, "dec-2", instance.EngineInstance);

            await Collector().SweepOnceAsync();
            engine.DecisionHistory.Add(evaluation);
            await Collector().SweepOnceAsync();

            (await RowsAsync(world)).Should().ContainSingle();
        }

        [Fact]
        public async Task AnEvaluationTheEngineStillListsIsAskedAboutAgainOnlyAfterTheSettlingTimeAsync()
        {
            var world = await SeedAsync(bind: false);
            var instance = await InstanceAsync(world);

            var evaluation = History(world, "dec-10", instance.EngineInstance);

            await Collector().SweepOnceAsync();
            engine.DecisionHistory.Add(evaluation);

            (await Collector().SweepOnceAsync()).Should().Be(0, "the engine was asked a moment ago");
            engine.DeletedDecisionHistory.Should().HaveCount(1);

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessDecisionLog.Where(w => w.TenantRegistryId == world.Tenant)
                    .Set(s => s.EngineDeletedDate, DateTime.UtcNow.AddMinutes(-11)).UpdateAsync();
            }

            (await Collector().SweepOnceAsync()).Should().Be(1);
            engine.DeletedDecisionHistory.Should().HaveCount(2);
            (await RowsAsync(world)).Should().ContainSingle();
        }

        [Fact]
        public async Task AFailedDeletionLeavesTheRowOutstandingBacksOffAndIsReportedUntilItSucceedsAsync()
        {
            var world = await SeedAsync(bind: false);
            var instance = await InstanceAsync(world);

            History(world, "dec-3", instance.EngineInstance);
            engine.DeleteDecisionHistoryFailures = 1;

            (await Collector().SweepOnceAsync()).Should().Be(0);

            var row = (await RowsAsync(world)).Single();

            row.EngineDeletedDate.Should().BeNull();
            row.EngineDeleteAttempts.Should().Be(1);
            row.EngineDeleteReason.Should().Be("ProcessEngineUnavailableException");
            engine.DecisionHistory.Should().ContainSingle("the engine still holds it");

            (await Collector().SweepOnceAsync()).Should().Be(0, "the back-off has not passed");

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessDecisionLog.Where(w => w.Id == row.Id)
                    .Set(s => s.EngineDeleteLastAttemptDate, DateTime.UtcNow.AddHours(-1)).UpdateAsync();
            }

            (await Collector().SweepOnceAsync()).Should().Be(1);
            (await RowsAsync(world)).Single().EngineDeletedDate.Should().NotBeNull();
            engine.DecisionHistory.Should().BeEmpty();
        }

        [Fact]
        public async Task ARowThatUsedEveryAttemptStaysOutstandingAndIsCountedAsExhaustedAsync()
        {
            var world = await SeedAsync(bind: false);
            var instance = await InstanceAsync(world);

            History(world, "dec-4", instance.EngineInstance);
            engine.DeleteDecisionHistoryFailures = 1;
            await Collector().SweepOnceAsync();

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessDecisionLog.Where(w => w.TenantRegistryId == world.Tenant)
                    .Set(s => s.EngineDeleteAttempts, ProcessDecisionRecorder.MaximumAttempts).UpdateAsync();
            }

            (await Collector().SweepOnceAsync()).Should().Be(0);

            var repository = new Jube.Data.Repository.ProcessDecisionLogRepository(Track(Fixture.GetApplicationDbContext()), world.Tenant);

            (await repository.CountOutstandingAsync()).Should().Be(1);
            (await repository.CountExhaustedAsync(ProcessDecisionRecorder.MaximumAttempts)).Should().Be(1);
        }

        [Fact]
        public async Task AnEvaluationNoProcessOwnsIsDeletedWithoutARowOnlyAfterTheGraceAsync()
        {
            var world = await SeedAsync(bind: false);

            History(world, "dec-5", null, DateTimeOffset.UtcNow.AddSeconds(-10));
            (await Collector().SweepOnceAsync()).Should().Be(0);
            engine.DecisionHistory.Should().ContainSingle();

            engine.DecisionHistory.Clear();
            History(world, "dec-6", null, DateTimeOffset.UtcNow.AddMinutes(-10));
            (await Collector().SweepOnceAsync()).Should().Be(1);
            engine.DecisionHistory.Should().BeEmpty();
            (await RowsAsync(world)).Should().BeEmpty();
        }

        [Fact]
        public async Task AStandaloneEvaluationIsLoggedForTheCaseWithoutAProcessAndTheEnginesCopyIsDeletedAsync()
        {
            var world = await SeedAsync(bind: false);

            engine.StandaloneResult = [new System.Collections.Generic.Dictionary<string, ProcessVariable>
            {
                ["queue"] = ProcessVariable.Text("senior")
            }];
            engine.StandaloneHistoryId = "dec-7";

            var evaluator = new ProcessDecisionEvaluator(Track(Fixture.GetApplicationDbContext()), engine, mapper, TestLog.NoOp);

            var result = await evaluator.EvaluateAsync(world.Tenant, "review_routing",
                new System.Collections.Generic.Dictionary<string, ProcessVariable>
                {
                    ["score"] = ProcessVariable.Text("812")
                }, world.CaseId, "PRC-1", world.Administrator);

            result.Should().ContainSingle();

            var row = (await RowsAsync(world)).Single();

            row.CaseId.Should().Be(world.CaseId);
            row.CaseKeyValue.Should().Be("PRC-1");
            row.ProcessInstanceId.Should().BeNull();
            row.EvaluatedUser.Should().Be(world.Administrator);
            row.EngineDeletedDate.Should().NotBeNull();
            engine.DecisionHistory.Should().BeEmpty("the engine's copy was deleted straight after the row was written");
        }

        [Fact]
        public async Task ACaseCanBeReadOnlyByAHolderOfTheCasePermissionWhoseRolesSeeTheCaseAsync()
        {
            var world = await SeedAsync(bind: false);
            var instance = await InstanceAsync(world);

            History(world, "dec-8", instance.EngineInstance);
            await Collector().SweepOnceAsync();

            var seen = await (await ServiceAsync(world.Administrator)).ListAsync(world.CaseId, null, null);

            seen.Should().ContainSingle();
            seen[0].Outputs.Select(o => o.Value).Should().Contain("senior");
            seen[0].Inputs.Should().ContainSingle(i => i.Name == "score" && i.Value == "812");
            seen[0].MatchedRuleIds.Should().Equal("rule-a");
            seen[0].EngineHistoryOutstanding.Should().BeFalse();

            (await (await ServiceAsync(world.Administrator)).ListAsync(world.CaseId, instance.Id + 999, null))
                .Should().BeEmpty();
            (await (await ServiceAsync(world.Administrator)).ListAsync(world.CaseId, null, "other")).Should().BeEmpty();

            var outsider = (await SeedUserAsync(world.Tenant, null, 1)).User;

            (await Record.ExceptionAsync(async () => await (await ServiceAsync(outsider)).ListAsync(world.CaseId, null, null)))
                .Should().BeOfType<NotFoundException>();

            (await Record.ExceptionAsync(async () => await (await ServiceAsync(world.NoPermission)).ListAsync(world.CaseId, null, null)))
                .Should().BeOfType<ForbiddenException>();
        }

        [Fact]
        public async Task ALogicallyDeletedRowIsNeverListedAsync()
        {
            var world = await SeedAsync(bind: false);
            var instance = await InstanceAsync(world);

            History(world, "dec-9", instance.EngineInstance);
            await Collector().SweepOnceAsync();

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessDecisionLog.Where(w => w.TenantRegistryId == world.Tenant)
                    .Set(s => s.Deleted, (byte)1).UpdateAsync();
            }

            (await (await ServiceAsync(world.Administrator)).ListAsync(world.CaseId, null, null)).Should().BeEmpty();
        }
    }
}
