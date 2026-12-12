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
using Jube.Cache.Orchestrator.Etcd;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;
using Jube.Test.Cache.Orchestrator.Fakes;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    public sealed class EtcdOrchestratorStoreTests
    {
        private const string Prefix = "/jube/resp-orchestrator/test/";

        private static readonly DateTime now = new(2026, 3, 4, 5, 6, 7, 890, DateTimeKind.Utc);

        private readonly FakeRespOrchestratorClock clock = new();
        private readonly FakeEtcdGateway etcd;
        private readonly EtcdOrchestratorStore store;

        public EtcdOrchestratorStoreTests()
        {
            etcd = new FakeEtcdGateway(clock);
            store = new EtcdOrchestratorStore(etcd, "test");
        }

        private Task<long> LeaseAsync()
        {
            return etcd.GrantLeaseAsync(6, CancellationToken.None);
        }

        private Task<RespOrchestratorSnapshot> ReadAsync()
        {
            return store.ReadAsync(CancellationToken.None);
        }

        private Task<long?> WriteAsync(long expected, long? term, string primary = "n1")
        {
            return store.TryWriteStateAsync(expected, term, new RespOrchestratorState { PrimaryNodeKey = primary },
                CancellationToken.None);
        }

        [Fact]
        public async Task AnEmptyKeyspaceReadsAsNothingAsync()
        {
            var snapshot = await ReadAsync();

            snapshot.Leader.Should().BeNull();
            snapshot.State.Should().BeNull();
            snapshot.StateModRevision.Should().Be(0);
            snapshot.Observers.Should().BeEmpty();
            snapshot.Departed.Should().BeEmpty();
        }

        [Fact]
        public async Task ADepartedMarkerIsClearedOnlyWhenNoObserverExistsAsync()
        {
            await store.PublishObservationAsync("here", await LeaseAsync(), new RespObserverReport(),
                CancellationToken.None);
            await store.MarkDepartedAsync("here", now, CancellationToken.None);
            await store.MarkDepartedAsync("gone", now, CancellationToken.None);

            await store.ClearDepartedAsync("here", CancellationToken.None);
            await store.ClearDepartedAsync("gone", CancellationToken.None);

            (await ReadAsync()).Departed.Should().Equal("here");
        }

        [Fact]
        public async Task TheLoserIsToldWhoHoldsLeadershipAsync()
        {
            var first = await store.TryAcquireLeaderAsync("a", await LeaseAsync(), now, CancellationToken.None);
            var second = await store.TryAcquireLeaderAsync("b", await LeaseAsync(), now, CancellationToken.None);

            second.Should().Be(first);
            (await ReadAsync()).Leader.Should().Be(first);
        }

        [Fact]
        public async Task StateRoundTripsWithIntentRosterAndUtcAsync()
        {
            var state = new RespOrchestratorState
            {
                TopologyKindId = RespOrchestratorTopologyKind.GarnetCluster,
                Formed = true,
                PrimaryNodeKey = "n1",
                PrimaryEndpoint = "garnet1:6379",
                PrimaryGeneration = 4,
                LastFailoverUtc = now,
                FailoverCount = 2,
                Intent = new RespFailoverIntent
                {
                    KindId = RespPlannedActionKind.Promote,
                    ByInstance = "a",
                    TargetNodeKey = "n2",
                    EvidenceId = RespOrchestratorEvidence.Silent,
                    DegradedQuorum = true,
                    CandidateOffset = 10,
                    IssuedUtc = now
                },
                Roster = new Dictionary<string, DateTime> { ["App-A"] = now },
                UpdatedByInstance = "a"
            };

            var written = await store.TryWriteStateAsync(0, null, state, CancellationToken.None);
            var snapshot = await ReadAsync();

            snapshot.StateModRevision.Should().Be(written!.Value);
            snapshot.State.Should().BeEquivalentTo(state);
            snapshot.State.LastFailoverUtc!.Value.Kind.Should().Be(DateTimeKind.Utc);
            snapshot.State.Roster["App-A"].Kind.Should().Be(DateTimeKind.Utc);
        }

        [Fact]
        public async Task AStaleRevisionIsRefusedAsync()
        {
            var first = await WriteAsync(0, null);
            var second = await WriteAsync(first!.Value, null, "n2");

            (await WriteAsync(first.Value, null, "n3")).Should().BeNull();
            (await WriteAsync(0, null, "n3")).Should().BeNull();

            var snapshot = await ReadAsync();
            snapshot.State.PrimaryNodeKey.Should().Be("n2");
            snapshot.StateModRevision.Should().Be(second!.Value);
        }

        [Fact]
        public async Task AMaintenanceWriteIsRefusedOnAStaleTermAsync()
        {
            var oldLease = await LeaseAsync();
            var old = await store.TryAcquireLeaderAsync("a", oldLease, now, CancellationToken.None);
            var written = await WriteAsync(0, old.Term);
            written.Should().NotBeNull();

            await etcd.RevokeLeaseAsync(oldLease, CancellationToken.None);
            (await WriteAsync(written!.Value, old.Term, "n2")).Should().BeNull();

            var next = await store.TryAcquireLeaderAsync("b", await LeaseAsync(), now, CancellationToken.None);
            next.Term.Should().BeGreaterThan(old.Term);
            (await WriteAsync(written.Value, old.Term, "n2")).Should().BeNull();
            (await WriteAsync(written.Value, next.Term, "n2")).Should().NotBeNull();
        }

        [Fact]
        public async Task ATermOfZeroNeverMeansThereIsNoLeaderAsync()
        {
            (await WriteAsync(0, 0)).Should().BeNull();
            (await ReadAsync()).State.Should().BeNull();
        }

        [Fact]
        public async Task OfManyConcurrentIntentWritesExactlyOneSucceedsAsync()
        {
            var revision = (await WriteAsync(0, null))!.Value;

            var results = await Task.WhenAll(Enumerable.Range(0, 20)
                .Select(index => Task.Run(() => WriteAsync(revision, null, $"n{index}"))));

            results.Count(result => result.HasValue).Should().Be(1);
        }

        [Fact]
        public async Task ObservationsAreLeaseBoundAndVanishWithTheLeaseAsync()
        {
            var lease = await LeaseAsync();
            var report = new RespObserverReport
            {
                PrimaryNodeKey = "n1",
                EvidenceId = RespOrchestratorEvidence.Hard,
                UnreachableSinceUtc = now,
                ReachableEndpoints = ["garnet2:6379"],
                ReportedUtc = now
            };

            await store.PublishObservationAsync("a", lease, report, CancellationToken.None);
            (await ReadAsync()).Observers["a"].Should().BeEquivalentTo(report);

            clock.Advance(6000);
            (await ReadAsync()).Observers.Should().BeEmpty();
        }

        [Fact]
        public Task AnObservationIsNeverPublishedWithoutALeaseAsync()
        {
            var act = () => store.PublishObservationAsync("a", 0, new RespObserverReport(), CancellationToken.None);

            return act.Should().ThrowAsync<ArgumentOutOfRangeException>();
        }

        [Fact]
        public async Task DepartedIsWrittenReadAndClearedByTheNextObservationAsync()
        {
            await store.MarkDepartedAsync("a", now, CancellationToken.None);
            await store.MarkDepartedAsync("b", now, CancellationToken.None);

            (await ReadAsync()).Departed.Should().BeEquivalentTo("a", "b");
            etcd.Find(Prefix + "departed/a")!.LeaseId.Should().Be(0);

            await store.PublishObservationAsync("a", await LeaseAsync(), new RespObserverReport(),
                CancellationToken.None);

            (await ReadAsync()).Departed.Should().Equal("b");
        }

        [Fact]
        public async Task ReleaseRemovesOwnLeaderAndObservationOnlyAsync()
        {
            var mine = await LeaseAsync();
            var theirs = await LeaseAsync();
            var leader = await store.TryAcquireLeaderAsync("a", mine, now, CancellationToken.None);
            await store.PublishObservationAsync("a", mine, new RespObserverReport(), CancellationToken.None);
            await store.PublishObservationAsync("b", theirs, new RespObserverReport(), CancellationToken.None);

            await store.ReleaseAsync("a", mine, leader.Term, CancellationToken.None);

            var snapshot = await ReadAsync();
            snapshot.Leader.Should().BeNull();
            snapshot.Observers.Keys.Should().Equal("b");
            (await etcd.KeepAliveAsync(mine, CancellationToken.None)).Should().BeFalse();
        }

        [Fact]
        public async Task ReleaseWithAStaleTermLeavesTheSuccessorAloneAsync()
        {
            var oldLease = await LeaseAsync();
            var old = await store.TryAcquireLeaderAsync("a", oldLease, now, CancellationToken.None);
            await etcd.RevokeLeaseAsync(oldLease, CancellationToken.None);
            var next = await store.TryAcquireLeaderAsync("b", await LeaseAsync(), now, CancellationToken.None);

            await store.ReleaseAsync("a", oldLease, old.Term, CancellationToken.None);

            (await ReadAsync()).Leader.Should().Be(next);
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("null")]
        [InlineData("{\"schema\":2}")]
        public Task AnUnreadableStateIsNeverReadAsNoStateAsync(string value)
        {
            etcd.PutRaw(Prefix + "state", value);

            var act = ReadAsync;

            return act.Should().ThrowAsync<EtcdUnavailableException>();
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("{}")]
        public async Task AnUnreadableObservationIsNeverAVoteAgainstThePrimaryAsync(string value)
        {
            etcd.PutRaw(Prefix + "observers/a", value, await LeaseAsync());

            (await ReadAsync()).Observers["a"].PrimaryReachable.Should().BeTrue();
        }

        [Fact]
        public async Task AnObservationWithoutALeaseIsNotCountedAsync()
        {
            etcd.PutRaw(Prefix + "observers/ghost", "{\"primaryReachable\":false}");

            (await ReadAsync()).Observers.Should().BeEmpty();
        }

        [Fact]
        public async Task AnotherClusterSharingAPrefixOfTheNameIsNotReadAsync()
        {
            etcd.PutRaw("/jube/resp-orchestrator/test2/state", "{}");

            (await ReadAsync()).State.Should().BeNull();
        }

        [Theory]
        [InlineData("")]
        [InlineData("a/b")]
        [InlineData(null)]
        public void AnInvalidClusterNameIsRefused(string name)
        {
            var act = () => new EtcdKeys(name);

            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public async Task TheWatchDeliversPutsAndDeletesAndReportsItsEndAsync()
        {
            using var source = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var start = (await ReadAsync()).Revision + 1;
            var lease = await LeaseAsync();
            await store.PublishObservationAsync("a", lease, new RespObserverReport(), CancellationToken.None);

            await using var watch = store.WatchAsync(start, source.Token).GetAsyncEnumerator(source.Token);
            (await watch.MoveNextAsync()).Should().BeTrue();
            watch.Current.Type.Should().Be(EtcdWatchEventType.Put);

            clock.Advance(6000);
            etcd.ExpireLeases();
            (await watch.MoveNextAsync()).Should().BeTrue();
            watch.Current.Type.Should().Be(EtcdWatchEventType.Delete);

            etcd.EndWatches();
            (await watch.MoveNextAsync()).Should().BeFalse();
        }
    }
}