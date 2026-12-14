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
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Reprocessing;
using Jube.Service.Query.ArchiveKeyReindex;
using Jube.Service.Query.ArchiveKeyReindex.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Service.Invoke.Models;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyEngineReprocessingTests(
        ArchiveKeyEngineAdaptationFixture fixture,
        DatabaseFixture database)
        : IClassFixture<ArchiveKeyEngineAdaptationFixture>, IAsyncLifetime
    {
        private const string ClaimedBy = "ZzEngineReprocessingNode";

        private static readonly ArchiveKeyReindexOptions options = new(1000, 0, 0);

        private readonly List<Guid> archiveGuids = [];

        private ModelScaffold? model;

        private ModelScaffold Model => model ?? throw new InvalidOperationException();

        public async Task InitializeAsync()
        {
            await ArchiveKeyEngineProbe.ApplySeedAsync();

            model = await fixture.CreateIsolatedAsync(new ModelScaffoldOptions
            {
                SourceModelId = await ArchiveKeyEngineProbe.SeededModelIdAsync(),
                ModelGuid = null
            }, ArchiveKeyEngineProbe.FlagAllKindsAsync);
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = database.GetDbContext();

            await dbContext.ArchiveKeyReindex.Where(w => w.EntityAnalysisModelId == Model.ModelId).DeleteAsync();

            await ArchiveKeySeed.CleanupAsync(dbContext, archiveGuids: archiveGuids);

            await dbContext.EntityAnalysisModelReprocessingRuleInstance
                .Where(w => w.EntityAnalysisModelReprocessingRule.EntityAnalysisModelId == Model.ModelId)
                .DeleteAsync();

            await dbContext.EntityAnalysisModelReprocessingRule.Where(w => w.EntityAnalysisModelId == Model.ModelId)
                .DeleteAsync();
        }

        [Fact]
        public async Task ReprocessingKeepsTheTtlCounterKeyAndTheHttpAdaptationKeyEqualToTheRewrittenJsonAsync()
        {
            var response = await fixture.Api.InvokeAsync(Model, ArchiveKeyEngineProbe.Request(5000));
            var entryGuid = Guid.Parse(response.String("EntityAnalysisModelInstanceEntryGuid")!);
            archiveGuids.Add(entryGuid);

            await ArchiveKeyEngineProbe.ArchivedJsonAsync(entryGuid);
            await ArchiveKeyEngineProbe.WaitForKeysAsync(entryGuid, 8);

            var instanceId = await CreateInstanceAsync();

            var result = await RunAsync();

            result.Outcome.Should().Be(ReprocessingRunOutcome.Completed, result.Failure);
            result.Processed.Should().Be(1);

            await using (var dbContext = database.GetDbContext())
            {
                (await dbContext.Archive.SingleAsync(s => s.EntityAnalysisModelInstanceEntryGuid == entryGuid))
                    .EntityAnalysisModelsReprocessingRuleInstanceId.Should().Be(instanceId);
            }

            var archive = await ArchiveKeyEngineProbe.ArchivedJsonAsync(entryGuid);

            var counter = archive.SelectToken("ttlCounter.DeclinesByAccount")!.ToObject<double>();

            var adaptation = archive.SelectToken("httpAdaptation.DeviceRisk.value")!.ToObject<double>();

            var counterRow = await ArchiveKeyEngineProbe.KeyRowAsync(entryGuid,
                (int)ArchiveKeyProcessingType.TtlCounter, "DeclinesByAccount");
            var adaptationRow = await ArchiveKeyEngineProbe.KeyRowAsync(entryGuid,
                (int)ArchiveKeyProcessingType.HttpAdaptation, "DeviceRisk");

            counterRow.Should().NotBeNull();
            adaptationRow.Should().NotBeNull();
            Convert.ToDouble(counterRow!["KeyValueLong"], CultureInfo.InvariantCulture).Should().Be(counter);
            Convert.ToDouble(adaptationRow!["KeyValueFloat"], CultureInfo.InvariantCulture).Should().Be(adaptation);

            (await ArchiveKeyEngineProbe.ScalarAsync(
                "SELECT count(*) FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid AND \"Deleted\" = 0 AND \"ProcessingTypeId\" IN (9, 13)",
                ("guid", entryGuid))).Should().Be(2);

            var state = await ArchiveKeyEngineProbe.SnapshotAsync(Model);

            await new ArchiveKeyReindexJob(ModelScaffold.ConnectionString, TestLog.NoOp, options)
                .RunCycleAsync(ClaimedBy);

            await using var reindexContext = database.GetDbContext();

            var rows = await reindexContext.ArchiveKeyReindex
                .Where(w => w.EntityAnalysisModelId == Model.ModelId && w.Deleted == 0).ToListAsync();

            rows.Should().HaveCount(state.ArchiveKeys!.Count);

            state.ArchiveKeys.Select(k => k.Key).Should().Contain("CustomerGroupId");

            foreach (var row in rows)
            {
                var name = state.ArchiveKeys.Single(s => s.SourceGuid == row.SourceGuid).Key;

                row.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Indexed, name);

                if (name == "DeclinesByAccount")
                {
                    row.WithValue.Should().BeGreaterThan(0, name);
                }

                row.Inserted.Should().Be(0, name);
                row.Updated.Should().Be(0, name);
                row.SampleMismatched.Should().Be(0, name);
            }
        }

        private static DbContext Db()
        {
            return DataConnectionDbContext.GetResilientDbContextDataConnection(ModelScaffold.ConnectionString,
                TestLog.NoOp);
        }

        private async Task<int> CreateInstanceAsync()
        {
            await using var dbContext = Db();

            var ruleId = await dbContext.InsertWithInt32IdentityAsync(
                new Jube.Data.Poco.EntityAnalysisModelReprocessingRule
                {
                    EntityAnalysisModelId = Model.ModelId, Name = "Reprocess" + Guid.NewGuid().ToString("N")[..8],
                    RuleScriptTypeId = 2,
                    CoderRuleScript = "If (Payload.CurrencyAmount > 50) Then\n   Return True\nEnd If",
                    BuilderRuleScript = "", Json = "{}", ReprocessingInterval = "y", ReprocessingValue = 10,
                    ReprocessingSample = 100, Active = 1, Deleted = 0, Priority = 1, Version = 1,
                    CreatedDate = DateTime.UtcNow, CreatedUser = "Test"
                });

            return await dbContext.InsertWithInt32IdentityAsync(
                new Jube.Data.Poco.EntityAnalysisModelReprocessingRuleInstance
                {
                    EntityAnalysisModelReprocessingRuleId = ruleId, StatusId = 0, CreatedDate = DateTime.UtcNow,
                    CreatedUser = "Test", Deleted = 0, Version = 1
                });
        }

        private async Task<ReprocessingRunResult> RunAsync()
        {
            var active = fixture.Engine.FindActiveModel(Model.ModelGuid)
                         ?? throw new InvalidOperationException("The isolated model is not loaded.");

            var starter = new ReprocessingTaskStarter(fixture.Engine.Engine.Context.Tasks.EntityAnalysisModelManager
                .Context)
            {
                ProgressInterval = TimeSpan.FromSeconds(10)
            };

            await using var dbContext = Db();

            return (await starter.RunNextAsync(dbContext,
                new KeyValuePair<int,
                    Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel>(
                    active.Instance.Id, active), CancellationToken.None))!;
        }
    }
}