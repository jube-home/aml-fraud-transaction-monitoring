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

using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Service.Reprocessing.Models;
using Xunit;

namespace Jube.Test.Service.Reprocessing
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ReprocessingReplayEffectsTests(ReprocessingReplayFixture fixture)
        : IClassFixture<ReprocessingReplayFixture>
    {
        private int Published(string exchange, string routingKey)
        {
            return fixture.Published.Count(c => c.Exchange == exchange && c.RoutingKey == routingKey);
        }

        [Fact]
        public async Task AReplayMakesNoHttpAdaptationCallAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var started = fixture.Stub.Requests;
            await model.InvokeAsync(ReplayModel.NewGroup());
            var afterLive = fixture.Stub.Requests;

            afterLive.Should().BeGreaterThan(started, "live traffic calls the adaptation endpoint");

            await model.ReplayAsync();

            fixture.Stub.Requests.Should().Be(afterLive);
        }

        [Fact]
        public async Task AReplayKeepsTheHttpAdaptationValueTheTransactionWasOriginallyGivenAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup());
            var before = (await model.ArchiveAsync(entry)).Json.SelectToken("httpAdaptation.DeviceRisk.value")!
                .ToObject<double>();

            await model.ReplayAsync();

            var kept = (await model.ArchiveAsync(entry)).Json.SelectToken("httpAdaptation.DeviceRisk.value");

            kept.Should().NotBeNull("the archived value is carried over, not dropped");
            kept!.ToObject<double>().Should().Be(before);
        }

        [Fact]
        public async Task AReplayPublishesNothingToAmqpAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var started = Published("jubeOutbound", "");
            await model.InvokeAsync(ReplayModel.NewGroup());
            var afterLive = Published("jubeOutbound", "");

            afterLive.Should().BeGreaterThan(started, "live traffic publishes the response when AMQP is on");

            await model.ReplayAsync();

            Published("jubeOutbound", "").Should().Be(afterLive);
        }

        [Fact]
        public async Task AReplayLeavesTheResponseElevationQueueAndTheModelCountersAsLiveLeftThemAsync()
        {
            await using var model =
                await fixture.CreateReplayModelAsync(new ReplayModelOptions { EnableResponseElevationLimit = true });

            await model.InvokeAsync(ReplayModel.NewGroup());
            model.LiveState().ResponseElevationQueue.Should().BeGreaterThan(0, "the live elevation was queued");

            model.DrainResponseElevationQueue();
            model.PrimeModelCounters(1_000_000);
            var before = model.LiveState();

            await model.ReplayAsync();

            var after = model.LiveState();

            after.ResponseElevationQueue.Should().Be(0);
            after.InvokeCounter.Should().BeLessThanOrEqualTo(before.InvokeCounter);
            after.GatewayCounter.Should().BeLessThanOrEqualTo(before.GatewayCounter);
            after.ResponseElevationCounter.Should().BeLessThanOrEqualTo(before.ResponseElevationCounter);
            after.ResponseElevationCount.Should().BeLessThanOrEqualTo(before.ResponseElevationCount);
            after.BillingJournal.Should().BeLessThanOrEqualTo(before.BillingJournal);
            after.GatewayRuleActivations.Should().BeLessThanOrEqualTo(before.GatewayRuleActivations);
            after.GatewayRuleEvaluations.Should().BeLessThanOrEqualTo(before.GatewayRuleEvaluations);
        }

        [Fact]
        public async Task ALiveTransactionAfterAReplayIsElevatedAsIfNoReplayHadRunAsync()
        {
            await using var model =
                await fixture.CreateReplayModelAsync(new ReplayModelOptions { EnableResponseElevationLimit = true });

            await model.InvokeAsync(ReplayModel.NewGroup());
            model.DrainResponseElevationQueue();

            await model.ReplayAsync();

            var live = await model.InvokeAsync(ReplayModel.NewGroup());

            (await model.ArchiveAsync(live)).ResponseElevation.Should().Be(2);
        }

        [Fact]
        public async Task ASecondLiveTransactionUnderTheResponseElevationLimitIsStillElevatedAsync()
        {
            await using var model =
                await fixture.CreateReplayModelAsync(new ReplayModelOptions { EnableResponseElevationLimit = true });

            var first = await model.InvokeAsync(ReplayModel.NewGroup());
            var second = await model.InvokeAsync(ReplayModel.NewGroup());

            (await model.ArchiveAsync(first)).ResponseElevation.Should().Be(2);
            (await model.ArchiveAsync(second)).ResponseElevation.Should().Be(2);
        }

        [Fact]
        public async Task ALiveTransactionAtTheResponseElevationLimitIsWithheldAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync(new ReplayModelOptions
                { EnableResponseElevationLimit = true, ResponseElevationLimitThreshold = 1 });

            var first = await model.InvokeAsync(ReplayModel.NewGroup());
            var second = await model.InvokeAsync(ReplayModel.NewGroup());

            (await model.ArchiveAsync(first)).ResponseElevation.Should().Be(2);
            (await model.ArchiveAsync(second)).ResponseElevation.Should().Be(0);
        }

        [Fact]
        public async Task AReplayDoesNotWriteTheSanctionsCacheAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            await model.InvokeAsync(ReplayModel.NewGroup());

            (await ReplayRespSnapshot.DeleteAsync(model.Scaffold, "Sanction")).Should()
                .BeGreaterThan(0, "live traffic wrote the sanctions cache");

            await model.ReplayAsync();

            (await ReplayRespSnapshot.TakeAsync(model.Scaffold, "Sanction")).Should().BeEmpty();
        }

        [Fact]
        public async Task AReplayThatTripsTheHttpCircuitBreakerDoesNotSuppressLiveAdaptationsAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            foreach (var _ in Enumerable.Range(0, 6))
            {
                await model.InvokeAsync(ReplayModel.NewGroup());
            }

            fixture.Stub.Failing = true;

            try
            {
                await model.ReplayAsync();
            }
            finally
            {
                fixture.Stub.Failing = false;
            }

            var live = await model.InvokeAsync(ReplayModel.NewGroup());

            var error = (await model.ArchiveAsync(live)).Json.SelectToken("httpAdaptation.DeviceRisk.error");

            (error == null || string.IsNullOrEmpty(error.ToString())).Should()
                .BeTrue($"the live adaptation reported: {error}");
        }

        [Fact]
        public async Task AReplayCreatesNoCasesNotificationsWebhooksOrHoldChangesAsync()
        {
            await using var model = await fixture.CreateReplayModelAsync();

            var entry = await model.InvokeAsync(ReplayModel.NewGroup(), 5000);

            await model.WaitForCountAsync(
                "SELECT count(*) FROM \"Case\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid", 1,
                ("guid", entry));

            var before = await model.ArchiveAsync(entry);
            var casesBefore = await model.CountAsync(
                "SELECT count(*) FROM \"Case\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid",
                ("guid", entry));
            var notificationsBefore = Published("", "jubeNotifications");
            var webhooksBefore = Published("", "jubeWebhooks");

            casesBefore.Should().BeGreaterThan(0, "live traffic raised a case");
            before.Json["hold"].Should().NotBeNull("the payment was held live");

            await model.ReplayAsync();

            var after = await model.ArchiveAsync(entry);

            (await model.CountAsync(
                    "SELECT count(*) FROM \"Case\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid",
                    ("guid", entry))).Should().Be(casesBefore);
            Published("", "jubeNotifications").Should().Be(notificationsBefore);
            Published("", "jubeWebhooks").Should().Be(webhooksBefore);
            after.Json["hold"]!.ToString().Should().Be(before.Json["hold"]!.ToString());
        }
    }
}
