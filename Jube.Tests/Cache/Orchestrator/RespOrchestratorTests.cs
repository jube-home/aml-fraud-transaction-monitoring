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
using Jube.Cache.Orchestrator;
using Jube.Data.Repository.Models;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.Transient;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    [Collection("RespOrchestrator")]
    public sealed class RespOrchestratorTests
    {
        private const RespOrchestratorTopologyKind Garnet = RespOrchestratorTopologyKind.GarnetCluster;
        private const RespOrchestratorTopologyKind Redis = RespOrchestratorTopologyKind.RedisReplication;

        private static string Roster(RespOrchestratorHarness harness)
        {
            return JObject.Parse(harness.Etcd.Find(harness.Keys.State)!.Value)["roster"]!.ToString();
        }

        [Theory]
        [InlineData(Garnet)]
        [InlineData(Redis)]
        public async Task AStartAgainstAHealthyStoreRaisesNoWarningAsync(RespOrchestratorTopologyKind kind)
        {
            var harness = await new RespOrchestratorHarness(kind).StartAsync(milliseconds: 20000);

            harness.Instances.Should().OnlyContain(instance =>
                instance.Orchestrator.CurrentQuorum.QuorumStateId == RespOrchestratorQuorumState.Healthy);
            harness.Events.Select(record => record.EventTypeId).Should().NotContain(
            [
                RespOrchestratorEventType.QuorumLost, RespOrchestratorEventType.QuorumDegraded,
                RespOrchestratorEventType.FailoverWithheld, RespOrchestratorEventType.RosterShrunk
            ]);
            harness.Instances.SelectMany(instance => instance.Log.Entries).Where(entry => entry.Level == "WARN")
                .Select(entry => entry.Message).Should().OnlyContain(message => message.Contains("adopted"));
            harness.Cluster.Commands.Should().BeEmpty();
        }

        [Theory]
        [InlineData(Garnet)]
        [InlineData(Redis)]
        public async Task ThreeOrchestratorsFormATopologyAndOnlyTheLeaderCommandsAsync(
            RespOrchestratorTopologyKind kind)
        {
            var harness = new RespOrchestratorHarness(kind, false);
            await harness.StartAsync(milliseconds: 20000);

            var leader = harness.Leader.Name;
            harness.Cluster.Commands.Should().NotBeEmpty().And.OnlyContain(command => command.Instance == leader);
            harness.State!.Formed.Should().BeTrue();
            harness.State.PrimaryEndpoint.Should().Be("node1:6379");
            harness.Cluster.Nodes.Skip(1).Should().OnlyContain(node =>
                !node.IsPrimary && node.PrimaryKey == harness.Cluster.Node(1).Key);

            if (kind == Garnet)
            {
                harness.State.PrimaryGeneration.Should().Be(1);
                harness.Cluster.Issued("form").Should().ContainSingle();
            }
        }

        [Theory]
        [InlineData(Garnet)]
        [InlineData(Redis)]
        public async Task AKilledPrimaryIsPromotedAfterTheHardWindowAndNotBeforeAsync(RespOrchestratorTopologyKind kind)
        {
            var harness = await new RespOrchestratorHarness(kind).StartAsync();
            var killed = harness.Clock.MonotonicMilliseconds;
            harness.Cluster.Node(1).Killed = true;
            harness.Cluster.Node(3).Offset = 1500;

            await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1);

            var promotion = harness.Cluster.Issued("promote").Should().ContainSingle().Subject;
            promotion.Node.Should().Be("node3");
            (promotion.At - killed).Should().BeGreaterThanOrEqualTo(500).And.BeLessThanOrEqualTo(1000);
            harness.State!.PrimaryEndpoint.Should().Be("node3:6379");
            harness.State.Intent.Should().BeNull();
            harness.Events.Should().ContainSingle(record =>
                record.EventTypeId == RespOrchestratorEventType.FailoverStarted &&
                record.EvidenceId == RespOrchestratorEvidence.Hard);
            harness.Events.Should().ContainSingle(record =>
                record.EventTypeId == RespOrchestratorEventType.FailoverCompleted);
        }

        [Fact]
        public async Task AFrozenPrimaryIsPromotedAfterTheSilentWindowAndNotBeforeAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            var frozen = harness.Clock.MonotonicMilliseconds;
            harness.Cluster.Node(1).Frozen = true;

            await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1);

            var promotion = harness.Cluster.Issued("promote").Should().ContainSingle().Subject;
            (promotion.At - frozen).Should().BeGreaterThanOrEqualTo(3000).And.BeLessThanOrEqualTo(3750);
        }

        [Theory]
        [InlineData(Garnet)]
        [InlineData(Redis)]
        public async Task TheLeaderDyingWithThePrimaryLeavesAFollowerToPromoteOnceAfterTheGraceAsync(
            RespOrchestratorTopologyKind kind)
        {
            var harness = await new RespOrchestratorHarness(kind).StartAsync();
            var leader = harness.Leader;
            var killed = harness.Clock.MonotonicMilliseconds;
            leader.Crashed = true;
            harness.Cluster.Node(1).Killed = true;

            await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1);
            await harness.RunAsync(3000);

            var promotion = harness.Cluster.Issued("promote").Should().ContainSingle().Subject;
            promotion.Instance.Should().NotBe(leader.Name);
            (promotion.At - killed).Should().BeGreaterThanOrEqualTo(1000).And.BeLessThanOrEqualTo(2000);
        }

        [Fact]
        public async Task APartitionedLeaderIssuesNothingAndTheOthersFailOverAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            var leader = harness.Leader;
            leader.Etcd.Partitioned = true;
            harness.Cluster.Node(1).Killed = true;

            await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1);
            await harness.RunAsync(10000);

            harness.Cluster.Commands.Should().NotContain(command => command.Instance == leader.Name);
            harness.Cluster.Issued("promote").Should().ContainSingle();
            leader.Orchestrator.CurrentQuorum.EtcdReachable.Should().BeFalse();
        }

        [Fact]
        public async Task ALeaderCutOffFromThePrimaryAloneDoesNotFailOverAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            harness.Cluster.Cut.Add((harness.Leader.Name, "node1"));

            await harness.RunAsync(15000);

            harness.Cluster.Issued("promote").Should().BeEmpty();
            harness.Leader.Log.Entries.Should().Contain(entry =>
                entry.Level == "WARN" && entry.Message.Contains("cannot reach the primary"));
        }

        [Fact]
        public async Task OneFailedProbePublishesNothingAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            var keys = harness.Instances.Select(instance => harness.Keys.Observer(instance.Name)).ToList();
            var before = keys.Select(key => harness.Etcd.Find(key)!.ModRevision).ToList();

            harness.Cluster.Node(1).Frozen = true;
            await harness.TickAsync();
            harness.Cluster.Node(1).Frozen = false;
            await harness.RunAsync(2000);

            keys.Select(key => JObject.Parse(harness.Etcd.Find(key)!.Value)["primaryReachable"]!.Value<bool>())
                .Should().AllBeEquivalentTo(true);
            keys.Select(key => harness.Etcd.Find(key)!.ModRevision).Should()
                .BeEquivalentTo(before, options => options.WithStrictOrdering());
        }

        [Fact]
        public async Task AnIntentLeftByADeadActorIsCompletedOnTheSameTargetAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            harness.Cluster.PromotionIgnored = true;
            harness.Cluster.Node(1).Killed = true;
            await harness.RunUntilAsync(() => harness.Cluster.Issued("promote").Any());

            var actor = harness.Cluster.Issued("promote").Single();
            var issued = harness.State!.Intent.IssuedUtc;
            harness.Instances.Single(instance => instance.Name == actor.Instance).Crashed = true;
            harness.Cluster.PromotionIgnored = false;

            var elapsed = await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1);

            elapsed.Should().BeLessThanOrEqualTo(2000);
            harness.Cluster.Issued("promote").Should().HaveCount(2).And.OnlyContain(item => item.Node == actor.Node);
            issued.Should().NotBe(default);
        }

        [Fact]
        public async Task RetriesKeepTheIntentAndTheTimeoutRunsFromTheFirstIssueThenAbortsFirstAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            harness.Cluster.PromotionIgnored = true;
            harness.Cluster.Node(1).Killed = true;
            await harness.RunUntilAsync(() => harness.Cluster.Issued("promote").Any());

            var intent = harness.State!.Intent;
            var first = harness.Cluster.Issued("promote").First().At;
            await harness.RunUntilAsync(() => harness.Cluster.Issued("promote").Count() >= 3);
            harness.State!.Intent.Should().Be(intent);

            string? stateAtAbort = null;
            harness.Cluster.OnCommand = (command, _) =>
            {
                if (command == "abort")
                {
                    stateAtAbort = harness.State!.Intent?.TargetNodeKey;
                }
            };

            await harness.RunUntilAsync(() => harness.State!.Intent == null);

            var abort = harness.Cluster.Issued("abort").Should().ContainSingle().Subject;
            (abort.At - first).Should().BeGreaterThanOrEqualTo(10000).And.BeLessThanOrEqualTo(10500);
            stateAtAbort.Should().Be(intent.TargetNodeKey);
            harness.State!.AbandonedTargetNodeKey.Should().Be(intent.TargetNodeKey);
            harness.Cluster.Issued("promote").Select(item => item.Node).Distinct().Should().ContainSingle();
            harness.Events.Should().ContainSingle(record =>
                record.EventTypeId == RespOrchestratorEventType.FailoverStarted);
        }

        [Fact]
        public async Task AnUnreadableStateIsNeverTreatedAsNoStateAsync()
        {
            var harness = new RespOrchestratorHarness(formed: false);
            harness.Etcd.PutRaw(harness.Keys.State, "not json");

            await harness.StartAsync(milliseconds: 20000);

            harness.Cluster.Commands.Should().BeEmpty();
            harness.Etcd.Find(harness.Keys.State)!.Value.Should().Be("not json");
            harness.Instances.Should().OnlyContain(instance =>
                instance.Log.Entries.Any(entry => entry.Message.Contains("cannot reach etcd")));
        }

        [Fact]
        public async Task AStateWriteThatCommitsLateLeadsToOnePromotionOfTheSameTargetAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();

            foreach (var instance in harness.Instances)
            {
                instance.Etcd.LoseNextStateWriteReply = instance == harness.Leader;
            }

            var leader = harness.Leader;
            harness.Cluster.Node(1).Killed = true;
            await harness.RunUntilAsync(() => harness.State?.Intent != null);
            var intent = harness.State!.Intent;
            harness.Cluster.Commands.Should().BeEmpty();
            intent.ByInstance.Should().Be(leader.Name);

            await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1);

            harness.Cluster.Issued("promote").Should().ContainSingle().Which.Node.Should()
                .Be(intent.TargetEndpoint.Split(':')[0]);
        }

        [Fact]
        public async Task ALeaseThatLapsesDuringTheIntentWriteStopsTheActorAndAnotherFinishesAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            var leader = harness.Leader;
            leader.Etcd.DelayNextStateWriteReplyMilliseconds = 4500;
            harness.Cluster.Node(1).Killed = true;
            await harness.RunUntilAsync(() => harness.State?.Intent != null);
            leader.Etcd.Partitioned = true;

            await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1);

            harness.Cluster.Commands.Should().NotContain(command => command.Instance == leader.Name);
            harness.Cluster.Issued("promote").Should().ContainSingle();
        }

        [Fact]
        public async Task AnEtcdOutageStopsEveryCommandWarnsOnceAndTheyResumeAfterwardsAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            _ = harness.Events;
            harness.Etcd.Unavailable = true;
            await harness.RunAsync(5000);
            harness.Cluster.Node(1).Killed = true;
            await harness.RunAsync(25000);

            harness.Cluster.Commands.Should().BeEmpty();
            harness.Instances.Should().OnlyContain(instance =>
                instance.Log.Entries.Count(entry => entry.Message.Contains("cannot reach etcd")) == 1);

            var cut = harness.Events.Count;
            harness.Etcd.Unavailable = false;

            var elapsed = await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1);
            await harness.RunAsync(10000);

            elapsed.Should().BeLessThanOrEqualTo(8000);
            harness.Cluster.Issued("promote").Should().ContainSingle();
            harness.Events.Skip(cut).Where(record => record is
            {
                EventTypeId: RespOrchestratorEventType.QuorumLost,
                PartyId: RespOrchestratorQuorumParty.Etcd or RespOrchestratorQuorumParty.Observers
            }).Should().BeEmpty();
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task AfterEveryInstanceRestartsTheStateIsResumedAndADeadPrimaryReplacedAsync(bool clean)
        {
            var harness = await new RespOrchestratorHarness().StartAsync();

            foreach (var instance in harness.Instances)
            {
                instance.Crashed = true;

                if (clean)
                {
                    await instance.Orchestrator.ShutdownAsync();
                }
            }

            harness.Cluster.Node(1).Killed = true;
            harness.Clock.Advance(20000);
            harness.Etcd.ExpireLeases();

            await harness.StartAsync(milliseconds: 0);
            var elapsed = await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1);

            elapsed.Should().BeLessThanOrEqualTo(8000);
            harness.Cluster.Issued("promote").Should().ContainSingle();
            harness.Cluster.Issued("form").Should().BeEmpty();
        }

        [Fact]
        public async Task AFailoverShortlyAfterAnInstanceFirstSeesTheLastOneIsHeldByTheCooldownAndThenAllowedAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            harness.Cluster.Node(1).Killed = true;
            await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1);
            var second = harness.Cluster.Primary()!;
            await harness.RunAsync(2000);
            second.Killed = true;

            var elapsed = await harness.RunUntilAsync(() => harness.State?.FailoverCount == 2, 60000);

            elapsed.Should().BeInRange(27000, 31000);
        }

        [Fact]
        public async Task AStalledProbeLoopLosesItsLeaseAndIsNotCountedLiveAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            var stalled = harness.Followers.First();
            harness.Cluster.Hung[stalled.Name] = new TaskCompletionSource();
            var blocked = stalled.Orchestrator.StepAsync(CancellationToken.None);
            stalled.Crashed = true;

            for (var tick = 0; tick < 28; tick++)
            {
                await stalled.Orchestrator.RenewStepAsync(CancellationToken.None);
                await harness.TickAsync();
            }

            harness.Etcd.Find(harness.Keys.Observer(stalled.Name)).Should().BeNull();
            harness.Leader.Orchestrator.CurrentQuorum.ObserversLive.Should().Be(2);

            harness.Cluster.Hung.Remove(stalled.Name, out var hung);
            hung!.SetResult();
            await blocked;
        }

        [Fact]
        public async Task TheReconfigureDelegateRunsOncePerInstancePerChangeOfPrimaryAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            var before = harness.Instances.Select(instance => instance.Reconfigured).ToList();

            harness.Cluster.Node(1).Killed = true;
            await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1);
            await harness.RunAsync(5000);

            harness.Instances.Select((instance, index) => instance.Reconfigured - before[index])
                .Should().AllBeEquivalentTo(1);
        }

        [Fact]
        public async Task ASentinelStopsEveryCommandWithinTheCheckIntervalAsync()
        {
            var harness = await new RespOrchestratorHarness(Redis).StartAsync();
            harness.Cluster.ExternalManager = true;
            await harness.RunAsync(10500);
            harness.Cluster.Node(1).Killed = true;

            await harness.RunAsync(20000);

            harness.Cluster.Commands.Should().BeEmpty();
            harness.Instances.Should().OnlyContain(instance =>
                instance.Orchestrator.CurrentQuorum.ModeId == RespOrchestratorMode.Refused);
            harness.Events.Should().Contain(record =>
                record.EventTypeId == RespOrchestratorEventType.ExternalManagerDetected);
        }

        [Fact]
        public async Task SwitchingOffMarksDepartedAndTheLeaderRemovesTheMarkerAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            var leaving = harness.Followers.First();
            leaving.Settings = leaving.Settings with { Enabled = false };
            await leaving.Orchestrator.StepAsync(CancellationToken.None);
            var sawMarker = harness.Etcd.Find(harness.Keys.Departed(leaving.Name)) != null;

            await harness.RunAsync(4000);

            sawMarker.Should().BeTrue();
            harness.Etcd.Find(harness.Keys.Observer(leaving.Name)).Should().BeNull();
            harness.Etcd.Find(harness.Keys.Departed(leaving.Name)).Should().BeNull();
            harness.State!.Roster.Should().HaveCount(2).And.NotContainKey(leaving.Name);
            leaving.Orchestrator.CurrentQuorum.Enabled.Should().BeFalse();
            harness.Events.Should().NotContain(record => record.EventTypeId == RespOrchestratorEventType.RosterShrunk);
            harness.Events.Should().Contain(record =>
                record.EventTypeId == RespOrchestratorEventType.DisabledOnInstance);
        }

        [Fact]
        public async Task AFollowerCompletingAPromotionLeavesTheRosterAloneAndTheLeaderRefreshesItAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            var leader = harness.Leader;
            var roster = Roster(harness);
            leader.Crashed = true;
            harness.Cluster.Node(1).Killed = true;

            await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1, 4000);

            Roster(harness).Should().Be(roster);

            await harness.RunAsync(30000);

            Roster(harness).Should().NotBe(roster);
        }

        [Fact]
        public async Task HardeningUpdatesTheStateSoTheNextStepIsNotAnAdoptionAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            _ = harness.Events;
            var adopted =
                harness.Events.Count(record => record.EventTypeId == RespOrchestratorEventType.PrimaryAdopted);
            harness.Cluster.Node(1).Generation = 0;

            await harness.RunAsync(8000);

            harness.Cluster.Issued("harden").Should().ContainSingle();
            harness.State!.PrimaryGeneration.Should().Be(harness.Cluster.Node(1).Generation);
            harness.Events.Count(record => record.EventTypeId == RespOrchestratorEventType.PrimaryAdopted)
                .Should().Be(adopted);
        }

        [Fact]
        public async Task AReturningRedisPrimaryIsDemotedAtOnceAndReportedOnceAsync()
        {
            var harness = await new RespOrchestratorHarness(Redis).StartAsync();
            var old = harness.Cluster.Node(1);
            old.Killed = true;
            await harness.RunUntilAsync(() => harness.State?.FailoverCount == 1);
            await harness.RunAsync(3000);
            harness.Cluster.Return(old);

            var elapsed = await harness.RunUntilAsync(() => !old.IsPrimary);

            elapsed.Should().BeLessThanOrEqualTo(500);
            harness.Events.Should().ContainSingle(record =>
                record.EventTypeId == RespOrchestratorEventType.StalePrimaryDemoted);
        }

        [Fact]
        public async Task AnIntentStampedTenMinutesAgoIsAgedFromWhenItIsFirstSeenAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync();
            harness.Cluster.PromotionIgnored = true;
            harness.Cluster.Node(1).Killed = true;
            await harness.RunUntilAsync(() => harness.Cluster.Issued("promote").Any());

            var state = harness.State!;
            var raw = JObject.Parse(harness.Etcd.Find(harness.Keys.State)!.Value);
            raw["intent"]!["issuedUtc"] = state.Intent.IssuedUtc.AddMinutes(-10);
            raw["intent"]!["byInstance"] = "gone";
            harness.Etcd.PutRaw(harness.Keys.State, raw.ToString());
            var commands = harness.Cluster.Commands.Count;

            await harness.TickAsync();

            harness.State!.Intent.Should().NotBeNull();
            harness.Cluster.Commands.Should().HaveCount(commands);

            await harness.RunAsync(8000);

            harness.Cluster.Issued("abort").Should().BeEmpty();
        }

        [Fact]
        public async Task AFailureSignalProbesImmediatelyAsync()
        {
            var harness = new RespOrchestratorHarness();
            var instance = harness.Add("app1");
            instance.Settings = instance.Settings with { ProbeIntervalMilliseconds = 60000 };
            using var stop = new CancellationTokenSource();
            var running = instance.Orchestrator.RunAsync(stop.Token);

            await Task.Delay(1000, CancellationToken.None);
            var before = harness.Cluster.Observations;
            await Task.Delay(300, CancellationToken.None);
            var quiet = harness.Cluster.Observations;
            RespFailureSignal.Raise("node1:6379", null, null, DateTime.UtcNow);
            await Task.Delay(500, CancellationToken.None);
            var after = harness.Cluster.Observations;

            await stop.CancelAsync();
            await running;

            (quiet - before).Should().BeLessThanOrEqualTo(3);
            after.Should().BeGreaterThan(quiet);
        }

        [Fact]
        public async Task CancellingTheCoordinatorLeavesNoLeaderOrObservationAndMarksDepartedAsync()
        {
            var harness = new RespOrchestratorHarness();
            var instance = harness.Add("app1");
            var cancellation = new CancellationTokenProvider();
            var coordinator = new TaskCoordinator(cancellation, new TestLog());
            var running = coordinator.RunAsync("RespOrchestrator",
                _ => instance.Orchestrator.StartAsync(coordinator));

            await Task.Delay(1500, CancellationToken.None);
            await TransientStep.HoldsAsync(() => harness.Etcd.Find(harness.Keys.Observer("app1")) is not null,
                TimeSpan.FromSeconds(30));
            var observed = harness.Etcd.Find(harness.Keys.Observer("app1"));
            cancellation.Cancel();
            await running.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

            observed.Should().NotBeNull();
            harness.Etcd.Find(harness.Keys.Observer("app1")).Should().BeNull();
            harness.Etcd.Find(harness.Keys.Leader).Should().BeNull();
            harness.Etcd.Find(harness.Keys.Departed("app1")).Should().NotBeNull();
        }

        [Fact]
        public async Task ASwitchedOffInstanceTouchesNoEtcdAndStartsWhenSwitchedOnAsync()
        {
            var harness = new RespOrchestratorHarness();
            var instance = harness.Add("app1");
            instance.Settings = instance.Settings with { Enabled = false };

            await harness.RunAsync(5000);

            harness.Etcd.Find(harness.Keys.Observer("app1")).Should().BeNull();
            harness.Cluster.Observations.Should().Be(3);
            instance.Orchestrator.CurrentQuorum.Enabled.Should().BeFalse();

            instance.Settings = instance.Settings with { Enabled = true };
            await harness.RunAsync(5000);

            harness.Etcd.Find(harness.Keys.Observer("app1")).Should().NotBeNull();
            instance.Orchestrator.CurrentQuorum.Enabled.Should().BeTrue();
        }

        [Fact]
        public async Task AChangedConnectionStringReleasesLeadershipAndAdoptsWithoutFormingAsync()
        {
            var harness = await new RespOrchestratorHarness().StartAsync(1);
            var instance = harness.Instances.Single();
            var term = instance.Orchestrator.Session!.Election.Term;
            instance.Settings = instance.Settings with { RespConnectionString = "node1:6379,node2:6379" };

            await harness.RunAsync(8000);

            instance.Orchestrator.Session!.Election.Term.Should().NotBeNull().And.NotBe(term);
            harness.Cluster.Issued("form").Should().BeEmpty();
            harness.State!.PrimaryEndpoint.Should().Be("node1:6379");
        }
    }
}