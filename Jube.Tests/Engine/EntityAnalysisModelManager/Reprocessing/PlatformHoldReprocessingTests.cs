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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Reprocessing;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ModelScaffolding;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Engine.EntityAnalysisModelManager.Reprocessing
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldReprocessingTests(ReprocessingModelFixture fixture)
        : IClassFixture<ReprocessingModelFixture>, IAsyncLifetime
    {
        private const int Documents = 300;
        private const int Rewritten = Documents - Documents / 100;

        public Task InitializeAsync()
        {
            PlatformHoldGate.Reset();

            return ClearAsync();
        }

        public Task DisposeAsync()
        {
            PlatformHoldGate.Reset();

            return ClearAsync();
        }

        private static DbContext Db()
        {
            return DataConnectionDbContext.GetResilientDbContextDataConnection(ModelScaffold.ConnectionString,
                TestLog.NoOp);
        }

        private KeyValuePair<int,
                global::Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel>
            Model()
        {
            var model = fixture.Engine.FindActiveModel(fixture.Shared.ModelGuid)
                        ?? throw new InvalidOperationException("The scaffolded model is not loaded.");

            return new KeyValuePair<int,
                global::Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel>(
                model.Instance.Id, model);
        }

        private async Task ClearAsync()
        {
            await using var dbContext = Db();
            var modelId = fixture.Shared.ModelId;

            await dbContext.ExecuteAsync(
                "delete from \"ArchiveKeyVersion\" v using \"ArchiveKey\" k, \"Archive\" a where v.\"ArchiveKeyId\" = k.\"Id\" and k.\"EntityAnalysisModelInstanceEntryGuid\" = a.\"EntityAnalysisModelInstanceEntryGuid\" and a.\"EntityAnalysisModelId\" = @id",
                new DataParameter("id", modelId));
            await dbContext.ExecuteAsync(
                "delete from \"ArchiveKey\" k using \"Archive\" a where k.\"EntityAnalysisModelInstanceEntryGuid\" = a.\"EntityAnalysisModelInstanceEntryGuid\" and a.\"EntityAnalysisModelId\" = @id",
                new DataParameter("id", modelId));
            await dbContext.ExecuteAsync(
                "delete from \"ArchiveVersion\" v using \"Archive\" a where v.\"ArchiveId\" = a.\"Id\" and a.\"EntityAnalysisModelId\" = @id",
                new DataParameter("id", modelId));
            await dbContext.ExecuteAsync("delete from \"Archive\" where \"EntityAnalysisModelId\" = @id",
                new DataParameter("id", modelId));

            await dbContext.EntityAnalysisModelReprocessingRuleInstance
                .Where(w => w.EntityAnalysisModelReprocessingRule.EntityAnalysisModelId == modelId).DeleteAsync();

            await dbContext.EntityAnalysisModelReprocessingRule.Where(w => w.EntityAnalysisModelId == modelId)
                .DeleteAsync();
        }

        private async Task<int> SeedAndCreateInstanceAsync()
        {
            await using var dbContext = Db();

            await dbContext.ExecuteAsync(
                "insert into \"Archive\" (\"Json\", \"EntityAnalysisModelInstanceEntryGuid\", \"EntryKeyValue\", " +
                "\"ResponseElevation\", \"EntityAnalysisModelId\", \"ActivationRuleCount\", \"CreatedDate\", \"ReferenceDate\") " +
                "select jsonb_build_object('payload', jsonb_build_object('AccountId', 'Acc' || (i % 7), 'TxnId', 'Txn' || i, " +
                "'CurrencyAmount', i % 100, 'TxnDateTime', to_char(timestamp '2024-01-01 00:00:00' + i * interval '1 second', 'YYYY-MM-DD\"T\"HH24:MI:SS'))), " +
                "gen_random_uuid(), 'Txn' || i, 0, @model, 0, (now() at time zone 'utc') - interval '1 hour', " +
                "timestamp '2024-01-01 00:00:00' + i * interval '1 second' from generate_series(1, @count) i",
                new DataParameter("model", fixture.Shared.ModelId), new DataParameter("count", Documents));

            var ruleId = await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisModelReprocessingRule
            {
                EntityAnalysisModelId = fixture.Shared.ModelId, Name = "Held" + Guid.NewGuid().ToString("N")[..8],
                RuleScriptTypeId = 2, CoderRuleScript = "Return True", BuilderRuleScript = "", Json = "{}",
                ReprocessingInterval = "y", ReprocessingValue = 10, ReprocessingSample = 100, Active = 1,
                Deleted = 0, Priority = 1, Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = "Test"
            });

            return await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisModelReprocessingRuleInstance
            {
                EntityAnalysisModelReprocessingRuleId = ruleId, StatusId = 0, CreatedDate = DateTime.UtcNow,
                CreatedUser = "Test", Deleted = 0, Version = 1
            });
        }

        private static async Task<int> ProcessedCountAsync(int instanceId)
        {
            await using var dbContext = Db();

            var instance = await dbContext.EntityAnalysisModelReprocessingRuleInstance
                .SingleAsync(w => w.Id == instanceId);

            return (int)instance.ProcessedCount.GetValueOrDefault();
        }

        private async Task<int> ReprocessedArchiveCountAsync()
        {
            await using var dbContext = Db();

            return await dbContext.Archive
                .CountAsync(w => w.EntityAnalysisModelId == fixture.Shared.ModelId && w.Version == 1);
        }

        private Task<ReprocessingRunResult?> StartRunAsync()
        {
            return Task.Run<ReprocessingRunResult?>(async () =>
            {
                await using var dbContext = Db();

                var starter =
                    new ReprocessingTaskStarter(fixture.Engine.Engine.Context.Tasks.EntityAnalysisModelManager
                        .Context) { ProgressInterval = TimeSpan.Zero };

                return await starter.RunNextAsync(dbContext, Model(), CancellationToken.None);
            });
        }

        private static bool ParkedByTheRun()
        {
            var names = PlatformHoldGate.Snapshot().ParkedNames;

            return names.Contains("Reprocessing") || names.Contains("Invoke");
        }

        private static async Task WaitUntilAsync(Func<Task<bool>> condition, string because)
        {
            var deadline = DateTime.UtcNow.AddSeconds(60);

            while (!await condition())
            {
                if (DateTime.UtcNow > deadline)
                {
                    throw new TimeoutException("Gave up waiting for: " + because);
                }

                await Task.Delay(20, CancellationToken.None);
            }
        }

        [Fact]
        public async Task AReprocessingRunStartedWhileHeldParksBeforeItsFirstPageAndCompletesOnReleaseAsync()
        {
            var instanceId = await SeedAndCreateInstanceAsync();

            PlatformHoldGate.Set(true);

            var run = StartRunAsync();

            await WaitUntilAsync(() => Task.FromResult(ParkedByTheRun()),
                "the reprocessing run to park at the gate");

            await Task.Delay(100, CancellationToken.None);

            run.IsCompleted.Should().BeFalse();
            (await ProcessedCountAsync(instanceId)).Should().Be(0);
            (await ReprocessedArchiveCountAsync()).Should().Be(0);

            PlatformHoldGate.Set(false);

            var result = (await run.WaitAsync(TimeSpan.FromSeconds(120)))!;

            result.Outcome.Should().Be(ReprocessingRunOutcome.Completed, result.Failure);
            result.Processed.Should().Be(Documents);
            result.Errors.Should().Be(0);
            (await ReprocessedArchiveCountAsync()).Should().Be(Rewritten);
        }

        [Fact]
        public async Task AReprocessingRunParksBetweenDocumentsWhenTheHoldLandsMidRunAsync()
        {
            var instanceId = await SeedAndCreateInstanceAsync();

            var run = StartRunAsync();

            await WaitUntilAsync(async () => await ProcessedCountAsync(instanceId) >= 1 || run.IsCompleted,
                "the run to process its first document");

            run.IsCompleted.Should().BeFalse("the run finished before the hold could land, so nothing was proved");

            PlatformHoldGate.Set(true);

            await WaitUntilAsync(() => Task.FromResult(ParkedByTheRun()),
                "the reprocessing run to park at the gate");

            PlatformHoldGate.IsHeld().Should().BeTrue("nothing else may release the hold while the run is parked");

            await Task.Delay(300, CancellationToken.None);

            var settled = await ProcessedCountAsync(instanceId);

            await Task.Delay(300, CancellationToken.None);

            (await ProcessedCountAsync(instanceId)).Should().Be(settled);
            settled.Should().BeLessThan(Documents);
            run.IsCompleted.Should().BeFalse();

            PlatformHoldGate.Set(false);

            var result = (await run.WaitAsync(TimeSpan.FromSeconds(120)))!;

            result.Outcome.Should().Be(ReprocessingRunOutcome.Completed, result.Failure);
            result.Processed.Should().Be(Documents);
            result.Errors.Should().Be(0);
            (await ReprocessedArchiveCountAsync()).Should().Be(Rewritten);
        }
    }
}