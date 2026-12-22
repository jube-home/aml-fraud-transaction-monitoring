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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query.GetGraphBuildPairsQuery;
using Jube.Service.Query.Graph.Jobs;
using Jube.Service.Query.Graph.Jobs.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Query.Graph
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class GraphBuildJobTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly GraphJobsSeed seed = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seed.CleanupAsync(dbContext);
        }

        [Fact]
        public async Task BuildsNodesEdgesAndEventsFromArchiveKeysAndIsIdempotentAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seed.SetupAsync(dbContext);
            var now = DateTime.UtcNow;
            await seed.TransactionAsync(dbContext, now.AddDays(-5), "A1", "B1", 100, "D1");
            await seed.TransactionAsync(dbContext, now.AddDays(-4), "A1", "B1", 300, "D1");
            await seed.TransactionAsync(dbContext, now.AddDays(-3), "A2", "B2", 50, "D1");
            await seed.TransactionAsync(dbContext, now.AddDays(-2), "A3", null, null, "D1");
            var job = Job();
            var definitions = await DefinitionsAsync(dbContext);

            var first = await job.BuildTenantAsync(dbContext, seed.TenantRegistryId, definitions);
            first.Events.Should().Be(7);

            var nodes = await dbContext.GraphNode
                .Where(n => n.Key == seed.AccountKey || n.Key == seed.DeviceKey || n.Key == seed.BeneficiaryKey)
                .ToListAsync();
            nodes.Select(n => n.Value).Should().BeEquivalentTo("A1", "A2", "A3", "B1", "B2", "D1");
            var nodeIds = nodes.Select(n => n.Id).ToList();
            var edges = await dbContext.GraphEdge.Where(e => nodeIds.Contains(e.FromNodeId)).ToListAsync();
            edges.Should().HaveCount(5);
            var pays = edges.Single(e => e.GraphRegistryEdgeGuid == seed.PaysDefinition && e.Count == 2);
            pays.AmountSum.Should().Be(400);
            pays.KindId.Should().Be(2);
            pays.Weight.Should().BeGreaterThan(0);
            pays.DecayedCount.Should().BeApproximately(1 + Math.Pow(2, -1d / 90), 1e-9);
            var events = await dbContext.GraphEdgeEvent.Where(e => e.GraphEdgeId == pays.Id).ToListAsync();
            events.Should().HaveCount(2);
            events.Select(e => e.Amount).Should().BeEquivalentTo([100d, 300d]);

            var second = await job.BuildTenantAsync(dbContext, seed.TenantRegistryId, definitions);
            second.Events.Should().Be(0);
            (await dbContext.GraphEdge.CountAsync(e => nodeIds.Contains(e.FromNodeId))).Should().Be(5);
        }

        [Fact]
        public async Task AnEdgeDefinitionAddedLaterIsBuiltFromTheTransactionsAlreadyTakenUpByAnotherAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seed.SetupAsync(dbContext);
            var now = DateTime.UtcNow;
            await seed.TransactionAsync(dbContext, now.AddDays(-5), "A1", "B1", 100, "D1");
            await seed.TransactionAsync(dbContext, now.AddDays(-4), "A1", "B1", 300, "D1");
            var job = Job();
            var definitions = await DefinitionsAsync(dbContext);
            var deviceOnly = definitions.Where(d => d.Guid == seed.DeviceDefinition).ToList();

            var first = await job.BuildTenantAsync(dbContext, seed.TenantRegistryId, deviceOnly);
            first.Events.Should().Be(2);
            (await dbContext.GraphEdge.CountAsync(e => e.GraphRegistryEdgeGuid == seed.PaysDefinition)).Should().Be(0);

            var second = await job.BuildTenantAsync(dbContext, seed.TenantRegistryId, definitions);
            second.Events.Should().Be(2);

            var pays = await dbContext.GraphEdge.SingleAsync(e => e.GraphRegistryEdgeGuid == seed.PaysDefinition);
            pays.Count.Should().Be(2);
            pays.AmountSum.Should().Be(400);
            (await dbContext.GraphEdge.SingleAsync(e => e.GraphRegistryEdgeGuid == seed.DeviceDefinition)).Count
                .Should().Be(2);

            var third = await job.BuildTenantAsync(dbContext, seed.TenantRegistryId, definitions);
            third.Events.Should().Be(0);
        }

        [Fact]
        public async Task ATransactionWithAnOlderKeyIdThanTheOldestByDateSampleIsStillBuiltAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seed.SetupAsync(dbContext);
            var now = DateTime.UtcNow;
            await seed.TransactionAsync(dbContext, now.AddHours(-1), "A1", "B1", 100, "D1");

            for (var i = 0; i < 1001; i++)
            {
                await seed.TransactionAsync(dbContext, now.AddHours(-23.9).AddSeconds(i), "OLD" + i, "OB" + i, 1,
                    "OD" + i);
            }

            var definitions = await DefinitionsAsync(dbContext);

            await new GraphBuildJob(fx.ConnectionString, TestLog.NoOp, 5000, 50, 1, 1000, false)
                .BuildTenantAsync(dbContext, seed.TenantRegistryId, definitions);

            var pays = await dbContext.GraphEdge.SingleAsync(e => e.GraphRegistryEdgeGuid == seed.PaysDefinition
                                                                  // ReSharper disable once CompareOfFloatsByEqualityOperator
                                                                  && e.AmountSum == 100);
            pays.Count.Should().Be(1);
        }

        [Fact]
        public async Task AnEdgeDefinitionOfOneModelMakesNothingFromTheTransactionsOfAnotherAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seed.SetupAsync(dbContext);
            await seed.TransactionAsync(dbContext, DateTime.UtcNow.AddDays(-5), "A1", "B1", 100, "D1");
            var job = Job();
            var definitions = await DefinitionsAsync(dbContext);
            var guids = definitions.Select(d => d.Guid).ToList();
            var otherModel = await dbContext.EntityAnalysisModel.Where(m => m.Id != seed.ModelId)
                .Select(m => m.Guid).FirstAsync();
            await dbContext.GraphRegistryEdge.Where(e => guids.Contains(e.Guid))
                .Set(s => s.EntityAnalysisModelGuid, otherModel).UpdateAsync();

            var elsewhere = await job.BuildTenantAsync(dbContext, seed.TenantRegistryId,
                await DefinitionsAsync(dbContext));

            elsewhere.Events.Should().Be(0);
            (await dbContext.GraphEdge.CountAsync(e => guids.Contains(e.GraphRegistryEdgeGuid))).Should().Be(0);

            await dbContext.GraphRegistryEdge.Where(e => guids.Contains(e.Guid))
                .Set(s => s.EntityAnalysisModelGuid, (Guid?)null).UpdateAsync();
            await seed.TransactionAsync(dbContext, DateTime.UtcNow.AddDays(-4), "A2", "B2", 50, "D2");

            var anywhere = await job.BuildTenantAsync(dbContext, seed.TenantRegistryId,
                await DefinitionsAsync(dbContext));

            anywhere.Events.Should().Be(2);
        }

        [Fact]
        public async Task ABuildThatFindsNothingNewStillRecordsWhenItRanAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seed.SetupAsync(dbContext);
            await seed.TransactionAsync(dbContext, DateTime.UtcNow.AddDays(-5), "A1", "B1", 100, "D1");
            var job = Job();
            var definitions = await DefinitionsAsync(dbContext);
            var guids = definitions.Select(d => d.Guid).ToList();
            await job.BuildTenantAsync(dbContext, seed.TenantRegistryId, definitions);
            var longAgo = DateTime.UtcNow.AddDays(-3);
            await dbContext.GraphBuildState.Where(s => guids.Contains(s.GraphRegistryEdgeGuid))
                .Set(s => s.LastRunDate, longAgo).UpdateAsync();

            var idle = await job.BuildTenantAsync(dbContext, seed.TenantRegistryId, definitions);

            idle.Events.Should().Be(0);
            var states = await dbContext.GraphBuildState.Where(s => guids.Contains(s.GraphRegistryEdgeGuid))
                .ToListAsync();
            states.Should().HaveCount(definitions.Count);
            states.Should().OnlyContain(s => s.LastRunDate > DateTime.UtcNow.AddMinutes(-5));
        }

        [Fact]
        public async Task RetractsAndRebuildsAReprocessedTransactionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seed.SetupAsync(dbContext);
            var entry = await seed.TransactionAsync(dbContext, DateTime.UtcNow.AddDays(-1), "A1", "B1", 100, "D1");
            var job = Job();
            var definitions = await DefinitionsAsync(dbContext);
            await job.BuildTenantAsync(dbContext, seed.TenantRegistryId, definitions);

            await dbContext.ArchiveKey.Where(k =>
                    k.EntityAnalysisModelInstanceEntryGuid == entry && k.Key == seed.BeneficiaryKey)
                .Set(k => k.KeyValueString, "B9").Set(k => k.Version, 2).UpdateAsync();
            var retracted = await job.ReprocessTenantAsync(dbContext, seed.TenantRegistryId, definitions);
            retracted.Should().Be(1);

            var b1 = await dbContext.GraphNode.FirstAsync(n => n.Key == seed.BeneficiaryKey && n.Value == "B1");
            var b9 = await dbContext.GraphNode.FirstAsync(n => n.Key == seed.BeneficiaryKey && n.Value == "B9");
            (await dbContext.GraphEdge.FirstAsync(e => e.ToNodeId == b1.Id)).Count.Should().Be(0);
            (await dbContext.GraphEdge.FirstAsync(e => e.ToNodeId == b9.Id)).Count.Should().Be(1);
            (await dbContext.GraphEdgeEvent.CountAsync(e =>
                    e.EntityAnalysisModelInstanceEntryGuid == entry && e.Retracted == 0))
                .Should().Be(2);
        }

        [Fact]
        public async Task ABuildStopsAtTheHorizonAndTakesTheLaterRowsOnceItAdvancesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seed.SetupAsync(dbContext);
            var now = DateTime.UtcNow;
            var early = await seed.TransactionAsync(dbContext, now.AddDays(-5), "A1", "B1", 100, "D1");
            var late = await seed.TransactionAsync(dbContext, now.AddDays(-4), "A2", "B2", 300, "D2");
            var horizon = await dbContext.ArchiveKey.Where(k => k.EntityAnalysisModelInstanceEntryGuid == early)
                .MaxAsync(k => k.Id);
            var job = Job();
            var definitions = await DefinitionsAsync(dbContext);

            var first = await job.BuildTenantAsync(dbContext, seed.TenantRegistryId, definitions, horizon);

            first.Events.Should().BeGreaterThan(0);
            var earlyEvents =
                await dbContext.GraphEdgeEvent.CountAsync(e => e.EntityAnalysisModelInstanceEntryGuid == early);
            earlyEvents.Should().BeGreaterThan(0);
            (await dbContext.GraphEdgeEvent.CountAsync(e => e.EntityAnalysisModelInstanceEntryGuid == late))
                .Should().Be(0, "a row above the horizon may still be waiting for a lower id to commit");

            var second = await job.BuildTenantAsync(dbContext, seed.TenantRegistryId, definitions);

            second.Events.Should().BeGreaterThan(0);
            (await dbContext.GraphEdgeEvent.CountAsync(e => e.EntityAnalysisModelInstanceEntryGuid == late))
                .Should().BeGreaterThan(0);
            (await dbContext.GraphEdgeEvent.CountAsync(e => e.EntityAnalysisModelInstanceEntryGuid == early))
                .Should().Be(earlyEvents, "the early rows are not built twice");
        }

        [Fact]
        public async Task ACycleReadsOnlyWhatWasVisibleAtThePreviousCycleAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seed.SetupAsync(dbContext);
            var entry = await seed.TransactionAsync(dbContext, DateTime.UtcNow.AddDays(-2), "A1", "B1", 100, "D1");
            var job = Job();

            await job.RunOnceAsync();

            (await dbContext.GraphEdgeEvent.CountAsync(e => e.EntityAnalysisModelInstanceEntryGuid == entry))
                .Should().Be(0, "the first cycle after a start only notes where the archive had reached");

            var second = await job.RunOnceAsync();

            second.Complete.Should().BeTrue("a cycle that read up to the archive and ran out of work is complete");

            (await dbContext.GraphEdgeEvent.CountAsync(e => e.EntityAnalysisModelInstanceEntryGuid == entry))
                .Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task ACycleThatRanOutOfBatchesBeforeCatchingUpIsNotCompleteAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seed.SetupAsync(dbContext);
            await seed.TransactionAsync(dbContext, DateTime.UtcNow.AddDays(-2), "A1", "B1", 100, "D1");
            await seed.TransactionAsync(dbContext, DateTime.UtcNow.AddDays(-2), "A2", "B2", 100, "D1");
            var job = new GraphBuildJob(fx.ConnectionString, TestLog.NoOp, 1, 1, 365, 1000, false);

            await job.RunOnceAsync();

            var second = await job.RunOnceAsync();

            second.Batches.Should().BeGreaterThan(0);
            second.Complete.Should().BeFalse("one batch of one row per cycle is not enough to catch up");
        }

        [Fact]
        public async Task FlagsAHubAboveTheDefinitionThresholdAndReweightsEdgesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seed.SetupAsync(dbContext, deviceHubThreshold: 3);
            var now = DateTime.UtcNow;

            for (var i = 1; i <= 5; i++)
            {
                await seed.TransactionAsync(dbContext, now.AddDays(-i), $"A{i}", null, null, "HUB");
            }

            await seed.TransactionAsync(dbContext, now.AddDays(-1), "A1", null, null, "D1");
            await seed.TransactionAsync(dbContext, now.AddDays(-1), "A2", null, null, "D1");
            var definitions = await DefinitionsAsync(dbContext);
            await Job().BuildTenantAsync(dbContext, seed.TenantRegistryId, definitions);

            var hubs = new GraphHubJob(fx.ConnectionString, TestLog.NoOp, 0.999, 50);
            await hubs.RunTenantAsync(dbContext, seed.TenantRegistryId);

            var hub = await dbContext.GraphNode.FirstAsync(n => n.Key == seed.DeviceKey && n.Value == "HUB");
            hub.Hub.Should().Be(1);
            hub.Degree.Should().Be(5);
            hub.HubByEdgeGuids.Should().Contain(seed.DeviceDefinition);
            var shared = await dbContext.GraphNode.FirstAsync(n => n.Key == seed.DeviceKey && n.Value == "D1");
            shared.Hub.Should().Be(0);
            var a1 = await dbContext.GraphNode.FirstAsync(n => n.Key == seed.AccountKey && n.Value == "A1");
            a1.HubNeighbourCount.Should().Be(1);
            var toHub = await dbContext.GraphEdge.Where(e => e.ToNodeId == hub.Id).ToListAsync();
            toHub.Should().OnlyContain(e => e.ToHub == 1);
            toHub.Should().OnlyContain(e => Math.Abs(e.Specificity - 1.0 / Math.Log(2 + 5)) < 1e-5);
        }

        [Fact]
        public async Task TwoNodesApplyingTheSameTransactionAtOnceCountItOnceAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seed.SetupAsync(dbContext);
            var entry = await seed.TransactionAsync(dbContext, DateTime.UtcNow.AddDays(-2), "A1", "B1", 100, "D1");
            var job = Job();
            var definitions = await DefinitionsAsync(dbContext);

            var pairs = await new GetGraphBuildPairsQuery(dbContext).ExecuteAsync(seed.TenantRegistryId,
                [.. definitions.Select(d => d.Guid)], [entry]);

            pairs.Should().NotBeEmpty();

            await using var first = fx.GetDbContext();
            await using var second = fx.GetDbContext();

            await Task.WhenAll(
                // ReSharper disable once AccessToDisposedClosure
                Task.Run(() => job.ApplyAsync(first, seed.TenantRegistryId, definitions, pairs)),
                // ReSharper disable once AccessToDisposedClosure
                Task.Run(() => job.ApplyAsync(second, seed.TenantRegistryId, definitions, pairs)));

            var duplicated = await dbContext.GraphEdgeEvent.Where(e => e.EntityAnalysisModelInstanceEntryGuid == entry)
                .GroupBy(e => new { e.GraphEdgeId, e.ArchiveId }).Where(g => g.Count() > 1).CountAsync();

            duplicated.Should().Be(0, "the second application must see the events the first one wrote");

            var pays = await dbContext.GraphEdge.SingleAsync(e => e.GraphRegistryEdgeGuid == seed.PaysDefinition);

            pays.Count.Should().Be(1);
            pays.AmountSum.Should().Be(100);
        }

        private GraphBuildJob Job() => new(fx.ConnectionString, TestLog.NoOp, 5000, 50, 365,
            1000, false);

        private async Task<System.Collections.Generic.List<GraphBuildDefinition>> DefinitionsAsync(
            Data.Context.DbContext dbContext)
        {
            return
            [
                .. (await new Data.Repository.GraphRegistryEdgeRepository(dbContext, seed.TenantRegistryId)
                    .GetByGraphRegistryGuidOrderByIdActiveOnlyAsync(seed.Registry))
                .Select(d => new GraphBuildDefinition(d.Guid, d.KindId!.Value, d.HalfLifeDays ?? 90, d.KindPrior ?? 1,
                    d.Restricted ?? 0))
            ];
        }
    }
}