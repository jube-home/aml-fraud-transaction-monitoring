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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Reprocessing;
using Jube.Test.Infrastructure;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Service.Reprocessing
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ReprocessingReplayRecordTests(ReprocessingReplayFixture fixture)
        : IClassFixture<ReprocessingReplayFixture>
    {
        [Fact]
        public async Task AReplayLeavesTagsAsTheyWereAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup());
            await model.TagAsync(entry, "Fraud", "Reviewed");

            var before = await model.ArchiveAsync(entry);
            before.Json["tag"]!.Select(t => t.ToString()).Should().Equal("Fraud", "Reviewed");

            await model.ReplayAsync();

            (await model.ArchiveAsync(entry)).Json["tag"]!.Select(t => t.ToString()).Should()
                .Equal("Fraud", "Reviewed");
        }

        [Fact]
        public async Task AReplayKeepsTheRecordedDeclineOfARuleNotFlaggedForReprocessingAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup(), 5000);
            var before = await model.ArchiveAsync(entry);

            before.ResponseElevation.Should().Be(6, "the unflagged VelocityDecline rule declined the payment live");

            await model.ReplayAsync();

            var after = await model.ArchiveAsync(entry);

            after.ResponseElevation.Should().Be(before.ResponseElevation);
            after.ActivationRuleId.Should().Be(before.ActivationRuleId);
            after.ActivationRuleCount.Should().Be(before.ActivationRuleCount);
        }

        [Fact]
        public async Task AReplayKeepsPayloadFieldsTheModelDoesNotDefineAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup());
            await model.SetPayloadFieldAsync(entry, "LegacyDeviceId", "device-777");

            (await model.ArchiveAsync(entry)).Json.SelectToken("payload.LegacyDeviceId")!.ToString().Should()
                .Be("device-777");

            await model.ReplayAsync();

            (await model.ArchiveAsync(entry)).Json.SelectToken("payload.LegacyDeviceId").Should().NotBeNull();
            (await model.ArchiveAsync(entry)).Json.SelectToken("payload.LegacyDeviceId")!.ToString().Should()
                .Be("device-777");
        }

        [Fact]
        public async Task AReplayOfAModelSampledAtOneInFiveRewritesNoRowAsEmptyAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entries = new System.Collections.Generic.List<Guid>();

            foreach (var _ in Enumerable.Range(0, 10))
            {
                entries.Add(await model.InvokeAsync(ReplayModel.NewGroup()));
            }

            foreach (var entry in entries)
            {
                (await model.ArchiveAsync(entry)).ResponseElevation.Should().BeGreaterThan(0);
            }

            model.SampleGatewayAt(0.2);

            await model.ReplayAsync();

            var blanked = 0;

            foreach (var entry in entries)
            {
                var row = await model.ArchiveAsync(entry);

                if (row.ResponseElevation is null or 0 || row.ActivationRuleCount is null or 0)
                {
                    blanked++;
                }
            }

            blanked.Should().Be(0, "every row passed the gateway when it was first processed");
        }

        [Fact]
        public async Task AReplayKeepsTheTtlCounterValueTheTransactionWasOriginallyGivenAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var group = ReplayModel.NewGroup();
            var first = await model.InvokeAsync(group, 5000);
            var second = await model.InvokeAsync(group, 5000);

            var firstValue = (await model.ArchiveAsync(first)).Json.SelectToken("ttlCounter.DeclinesByAccount")!
                .ToObject<double>();
            var secondValue = (await model.ArchiveAsync(second)).Json.SelectToken("ttlCounter.DeclinesByAccount")!
                .ToObject<double>();

            firstValue.Should().NotBe(secondValue, "the second transaction saw the first one's increment");

            await model.ReplayAsync();

            (await model.ArchiveAsync(first)).Json.SelectToken("ttlCounter.DeclinesByAccount")!.ToObject<double>()
                .Should().Be(firstValue);
            (await model.ArchiveAsync(second)).Json.SelectToken("ttlCounter.DeclinesByAccount")!.ToObject<double>()
                .Should().Be(secondValue);
        }

        [Fact]
        public async Task AReplayNeverIncrementsATtlCounterAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var group = ReplayModel.NewGroup();
            await model.InvokeAsync(group, 5000);
            await model.InvokeAsync(group, 5000);

            var before = await ReplayRespSnapshot.TakeAsync(model.Scaffold, "TtlCounter");

            before.Should().NotBeEmpty("live traffic incremented the counter");

            await model.ReplayAsync();

            (await ReplayRespSnapshot.TakeAsync(model.Scaffold, "TtlCounter")).Should().Equal(before);
        }

        [Fact]
        public async Task AReplayKeepsAnAbstractionValueTheCacheNoLongerCoversAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var group = ReplayModel.NewGroup();
            await model.InvokeAsync(group);
            var entry = await model.InvokeAsync(group);

            var before = (await model.ArchiveAsync(entry)).Json.SelectToken("abstraction.VolumeIn24h")!
                .ToObject<double>();

            before.Should().BeGreaterThan(0);

            await ReplayRespSnapshot.DeleteAsync(model.Scaffold, "");

            var result = await model.ReplayAsync();

            (await model.ArchiveAsync(entry)).Json.SelectToken("abstraction.VolumeIn24h")!.ToObject<double>().Should()
                .Be(before);
            result.PartialHistory.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task AReplayKeepsTheArchiveCreatedDateAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup());
            var before = await model.ArchiveAsync(entry);

            await model.ReplayAsync();

            var after = await model.ArchiveAsync(entry);

            after.CreatedDate.Should().Be(before.CreatedDate);
            after.Json["createdDate"].Should().NotBeNull();
            after.Json["createdDate"]!.ToString().Should().Be(before.Json["createdDate"]!.ToString());
        }

        [Fact]
        public async Task AReplayKeepsTheArchiveKeyOfAnInlineScriptPropertyWhoseValueIsStillInTheJsonAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var group = ReplayModel.NewGroup();
            var entry = await model.InvokeAsync(group, 2500);

            const string keySql =
                "SELECT count(*) FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid AND \"Key\" = 'CustomerGroupId' AND \"KeyValueString\" = @value AND \"Deleted\" = 0";

            (await model.WaitForCountAsync(keySql, 1, ("guid", entry), ("value", group))).Should().Be(1);

            await model.ReplayAsync();

            (await model.ArchiveAsync(entry)).Json.ToString().Should().Contain(group);
            (await model.CountAsync(keySql, ("guid", entry), ("value", group))).Should().Be(1);
        }

        [Fact]
        public async Task ThePreviousArchiveRowIsKeptInArchiveVersionAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup(), 5000);
            var before = await model.ArchiveAsync(entry);

            await model.ReplayAsync();

            var versions = await model.PreviousVersionsAsync(entry);
            var after = await model.ArchiveAsync(entry);

            versions.Should().ContainSingle();
            JToken.DeepEquals(versions[0].Json, before.Json).Should().BeTrue();
            versions[0].ResponseElevation.Should().Be(before.ResponseElevation);
            versions[0].CreatedDate.Should().Be(before.CreatedDate);
            after.Version.Should().Be(before.Version + 1);
            after.InstanceId.Should().NotBeNull();
        }

        [Fact]
        public async Task AValueThatNoLongerConvertsToItsFieldTypeCostsOneRowNotTheRunAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var group = ReplayModel.NewGroup();
            var first = await model.InvokeAsync(group);
            var second = await model.InvokeAsync(group);

            await model.InsertArchiveRowWithPayloadValueAsync(first, "CurrencyAmount", "not-a-number",
                DateTime.UtcNow.AddMinutes(-1));

            var instance = await model.CreateInstanceAsync();

            var result = await model.TryRunNextAsync();

            result.Should().NotBeNull();
            result!.Outcome.Should().Be(ReprocessingRunOutcome.Completed, result.Failure);
            result.Errors.Should().Be(1);

            (await model.ArchiveAsync(first)).InstanceId.Should().Be(instance);
            (await model.ArchiveAsync(second)).InstanceId.Should().Be(instance);
        }

        [ReprocessingGapFact(5,
            "an interrupted run goes back to the start, so the rows of the pages already done are rewritten again.")]
        public async Task AnInterruptedRunDoesNotStartAgainFromTheBeginningAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var rows = await model.SeedPlainArchiveRowsAsync(ReprocessingReplayFixture.BulkLimit * 2 + 2);

            await model.CreateInstanceAsync();

            using var cancellation = new CancellationTokenSource();
            var pages = 0;

            var interrupted = model.NewStarter(TimeSpan.Zero, _ =>
            {
                if (Interlocked.Increment(ref pages) == 1)
                {
#pragma warning disable AsyncFixer02
                    // ReSharper disable once AccessToDisposedClosure
                    cancellation.Cancel();
#pragma warning restore AsyncFixer02
                }
            });

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                model.TryRunNextAsync(interrupted, cancellation.Token));

            // ReSharper disable once MethodSupportsCancellation
            var result = await model.TryRunNextAsync();

            result!.Outcome.Should().Be(ReprocessingRunOutcome.Completed, result.Failure);

            foreach (var row in rows)
            {
                (await model.ArchiveVersionCountAsync(row)).Should().Be(1, $"{row} should be rewritten exactly once");
            }
        }

        [Fact]
        public async Task TwoRunsOnOneModelDoNotOverlapAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            await model.SeedPlainArchiveRowsAsync(ReprocessingReplayFixture.BulkLimit * 2);

            await model.CreateInstanceAsync();
            await model.CreateInstanceAsync();

            using var entered = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();

            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            var first = Task.Run(() => model.TryRunNextAsync(model.NewStarter(TimeSpan.Zero, _ =>
            {
                // ReSharper disable once AccessToDisposedClosure
                entered.Set();
                // ReSharper disable once AccessToDisposedClosure
                release.Wait(TimeSpan.FromSeconds(60));
            })));

            entered.Wait(TimeSpan.FromSeconds(60)).Should().BeTrue("the first run reached its first page");

            ReprocessingRunResult?
                second;

            try
            {
                second = await model.TryRunNextAsync().WaitAsync(TimeSpan.FromSeconds(60));
            }
            finally
            {
                release.Set();
            }

            await first;

            second.Should().BeNull("the model already has a run in progress");
        }
    }
}