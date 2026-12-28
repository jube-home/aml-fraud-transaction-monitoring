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
using Jube.Cache.Orchestrator;
using Jube.Cache.Orchestrator.Etcd;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Models;
using Jube.Test.Cache.Orchestrator.Fakes;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    public sealed class EtcdLeaderElectionTests
    {
        private const string LeaderKey = "/jube/resp-orchestrator/test/leader";

        private readonly FakeRespOrchestratorClock clock = new();
        private readonly FakeEtcdGateway etcd;

        public EtcdLeaderElectionTests()
        {
            etcd = new FakeEtcdGateway(clock);
        }

        private (EtcdLeaderElection Election, FakeEtcdPartition Link) Instance(string name)
        {
            var link = new FakeEtcdPartition(etcd, clock);

            return (new EtcdLeaderElection(link, new EtcdOrchestratorStore(link, "test"), clock, name, 6), link);
        }

        private static async Task<bool> JoinAsync(EtcdLeaderElection election)
        {
            await election.RenewAsync(CancellationToken.None);

            return await election.CampaignAsync(CancellationToken.None);
        }

        [Fact]
        public async Task ExactlyOneWinsAsync()
        {
            var instances = Enumerable.Range(0, 8).Select(index => Instance($"app{index}").Election).ToList();

            foreach (var instance in instances)
            {
                await instance.RenewAsync(CancellationToken.None);
            }

            var results = await Task.WhenAll(instances.Select(item => item.CampaignAsync(CancellationToken.None)));

            results.Count(won => won).Should().Be(1);
            instances.Count(item => item.IsLeader).Should().Be(1);
            instances.Single(item => item.IsLeader).Term.Should().Be(etcd.Find(LeaderKey)!.CreateRevision);
            instances.Where(item => !item.IsLeader).Should()
                .OnlyContain(item => item.Term == null && item.LeadershipToken.IsCancellationRequested
                                                       && item.HoldsValidLease);
        }

        [Fact]
        public async Task NoLeaseNoCampaignAsync()
        {
            var election = Instance("a").Election;

            (await election.CampaignAsync(CancellationToken.None)).Should().BeFalse();

            election.HoldsValidLease.Should().BeFalse();
            election.LeaseId.Should().BeNull();
            etcd.Find(LeaderKey).Should().BeNull();
        }

        [Fact]
        public async Task CampaigningAgainKeepsTheTermAndTheTokenAsync()
        {
            var election = Instance("a").Election;
            await JoinAsync(election);
            var term = election.Term;
            var token = election.LeadershipToken;

            (await election.CampaignAsync(CancellationToken.None)).Should().BeTrue();

            election.Term.Should().Be(term);
            token.IsCancellationRequested.Should().BeFalse();
        }

        [Fact]
        public async Task DeadlinePassingEndsLeadershipAndTheLeaseBeforeEtcdExpiresItAsync()
        {
            var election = Instance("a").Election;
            await JoinAsync(election);
            var token = election.LeadershipToken;

            clock.Advance(3999);
            election.IsLeader.Should().BeTrue();
            election.HoldsValidLease.Should().BeTrue();

            clock.Advance(1);
            election.HoldsValidLease.Should().BeFalse();
            election.IsLeader.Should().BeFalse();
            election.Term.Should().BeNull();
            election.LeaseId.Should().BeNull();
            token.IsCancellationRequested.Should().BeTrue();
            etcd.Find(LeaderKey).Should().NotBeNull();
        }

        [Fact]
        public async Task TheDeadlineIsTakenBeforeTheKeepAliveIsSentAsync()
        {
            var (election, link) = Instance("a");
            await JoinAsync(election);

            clock.Advance(1000);
            link.ReplyDelayMilliseconds = 2000;
            await election.RenewAsync(CancellationToken.None);

            election.HoldsValidLease.Should().BeTrue();
            clock.Advance(1999);
            election.IsLeader.Should().BeTrue();
            clock.Advance(1);
            election.IsLeader.Should().BeFalse();
        }

        [Fact]
        public async Task AKeepAliveAnsweredAfterTheOldDeadlineDoesNotKeepLeadershipAsync()
        {
            var (election, link) = Instance("a");
            await JoinAsync(election);
            var token = election.LeadershipToken;

            clock.Advance(1000);
            link.ReplyDelayMilliseconds = 3000;
            (await election.RenewAsync(CancellationToken.None)).Should().BeTrue();

            election.IsLeader.Should().BeFalse();
            token.IsCancellationRequested.Should().BeTrue();
        }

        [Fact]
        public async Task AGrantWhoseReplyComesTooLateIsNotValidAsync()
        {
            var (election, link) = Instance("a");
            link.ReplyDelayMilliseconds = 4000;

            (await election.RenewAsync(CancellationToken.None)).Should().BeFalse();

            link.ReplyDelayMilliseconds = 0;
            (await election.CampaignAsync(CancellationToken.None)).Should().BeFalse();
        }

        [Fact]
        public async Task ACampaignAnsweredAfterTheDeadlineDoesNotLeadAsync()
        {
            var (election, link) = Instance("a");
            await election.RenewAsync(CancellationToken.None);
            link.ReplyDelayMilliseconds = 4000;

            (await election.CampaignAsync(CancellationToken.None)).Should().BeFalse();

            election.IsLeader.Should().BeFalse();
        }

        [Fact]
        public async Task ALapsedLeaderMustCampaignAgainEvenWhenItsLeaseSurvivedAsync()
        {
            var election = Instance("a").Election;
            await JoinAsync(election);
            var term = election.Term;

            clock.Advance(4500);
            (await election.RenewAsync(CancellationToken.None)).Should().BeTrue();
            election.IsLeader.Should().BeFalse();

            (await election.CampaignAsync(CancellationToken.None)).Should().BeTrue();
            election.Term.Should().Be(term);
            election.LeadershipToken.IsCancellationRequested.Should().BeFalse();
        }

        [Fact]
        public async Task LeaseExpiryFreesTheKeyAndTheTermGrowsAsync()
        {
            var (first, firstLink) = Instance("a");
            var (second, _) = Instance("b");
            await JoinAsync(first);
            (await JoinAsync(second)).Should().BeFalse();
            var firstTerm = first.Term;

            firstLink.Partitioned = true;

            for (var elapsed = 0; elapsed < 6000; elapsed += 2000)
            {
                clock.Advance(2000);
                await second.RenewAsync(CancellationToken.None);
            }

            (await second.CampaignAsync(CancellationToken.None)).Should().BeTrue();
            second.Term.Should().BeGreaterThan(firstTerm!.Value);
            first.IsLeader.Should().BeFalse();

            firstLink.Partitioned = false;
            (await first.RenewAsync(CancellationToken.None)).Should().BeFalse();
            first.LeaseId.Should().BeNull();
            (await JoinAsync(first)).Should().BeFalse();
            second.IsLeader.Should().BeTrue();
        }

        [Fact]
        public async Task FailureNeverYieldsLeadershipAsync()
        {
            var (election, link) = Instance("a");
            etcd.Unavailable = true;

            var renew = () => election.RenewAsync(CancellationToken.None);
            await renew.Should().ThrowAsync<EtcdUnavailableException>();
            (await election.CampaignAsync(CancellationToken.None)).Should().BeFalse();

            etcd.Unavailable = false;
            await election.RenewAsync(CancellationToken.None);
            link.Partitioned = true;
            var campaign = () => election.CampaignAsync(CancellationToken.None);
            await campaign.Should().ThrowAsync<EtcdUnavailableException>();

            election.IsLeader.Should().BeFalse();
            election.LeadershipToken.IsCancellationRequested.Should().BeTrue();
        }

        [Fact]
        public async Task ACampaignAppliedButUnansweredIsNotLeadershipUntilConfirmedAsync()
        {
            var (election, link) = Instance("a");
            await election.RenewAsync(CancellationToken.None);
            link.LoseReplies = true;

            var campaign = () => election.CampaignAsync(CancellationToken.None);
            await campaign.Should().ThrowAsync<EtcdUnavailableException>();
            election.IsLeader.Should().BeFalse();

            link.LoseReplies = false;
            (await election.CampaignAsync(CancellationToken.None)).Should().BeTrue();
            election.Term.Should().Be(etcd.Find(LeaderKey)!.CreateRevision);
        }

        [Fact]
        public async Task FailedKeepAlivesDoNotExtendTheDeadlineAsync()
        {
            var (election, link) = Instance("a");
            await JoinAsync(election);
            link.LoseReplies = true;

            clock.Advance(2000);
            var renew = () => election.RenewAsync(CancellationToken.None);
            await renew.Should().ThrowAsync<EtcdUnavailableException>();
            election.IsLeader.Should().BeTrue();

            clock.Advance(2000);
            election.IsLeader.Should().BeFalse();
            election.HoldsValidLease.Should().BeFalse();
        }

        [Fact]
        public async Task ObservingAnotherLeaderOrNoneDropsLeadershipAndNeverGrantsItAsync()
        {
            var election = Instance("a").Election;
            await JoinAsync(election);
            var token = election.LeadershipToken;
            var own = new RespLeaderRecord { Term = election.Term!.Value, LeaseId = election.LeaseId!.Value };

            election.Observe(own);
            election.IsLeader.Should().BeTrue();

            election.Observe(null);
            election.IsLeader.Should().BeFalse();
            token.IsCancellationRequested.Should().BeTrue();

            election.Observe(own);
            election.IsLeader.Should().BeFalse();
        }

        [Fact]
        public async Task ReleaseGivesUpLeadershipAtOnceAndFreesTheKeyAsync()
        {
            var first = Instance("a").Election;
            var second = Instance("b").Election;
            await JoinAsync(first);
            await second.RenewAsync(CancellationToken.None);
            var token = first.LeadershipToken;

            await first.ReleaseAsync(CancellationToken.None);

            first.IsLeader.Should().BeFalse();
            first.HoldsValidLease.Should().BeFalse();
            token.IsCancellationRequested.Should().BeTrue();
            (await second.CampaignAsync(CancellationToken.None)).Should().BeTrue();
        }

        [Fact]
        public async Task ReleaseWhileCutOffStillGivesUpLeadershipLocallyAsync()
        {
            var (election, link) = Instance("a");
            await JoinAsync(election);
            link.Partitioned = true;

            var release = () => election.ReleaseAsync(CancellationToken.None);

            await release.Should().ThrowAsync<EtcdUnavailableException>();
            election.IsLeader.Should().BeFalse();
            election.LeaseId.Should().BeNull();
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        [InlineData(8)]
        public async Task NeverTwoLeadersUnderRandomPartitionsDelaysAndLostRepliesAsync(int seed)
        {
            var random = new Random(seed);
            var instances = Enumerable.Range(0, 5).Select(index => Instance($"app{index}")).ToList();
            var terms = new List<long>();

            for (var step = 0; step < 4000; step++)
            {
                var (election, link) = instances[random.Next(instances.Count)];
                link.Partitioned = random.Next(10) == 0 ? !link.Partitioned : link.Partitioned;
                link.LoseReplies = random.Next(10) == 0;
                link.RequestDelayMilliseconds = random.Next(8) == 0 ? random.Next(5000) : 0;
                link.ReplyDelayMilliseconds = random.Next(8) == 0 ? random.Next(5000) : 0;

                try
                {
                    switch (random.Next(10))
                    {
                        case < 4:
                            await election.RenewAsync(CancellationToken.None);

                            break;
                        case < 8:
                            await election.CampaignAsync(CancellationToken.None);

                            break;
                        case 8:
                            clock.Advance(random.Next(1500));

                            break;
                        default:
                            if (random.Next(5) == 0)
                            {
                                await election.ReleaseAsync(CancellationToken.None);
                            }

                            break;
                    }
                }
                // codeql[cs/empty-catch-block]
                catch (EtcdUnavailableException)
                {
                }

                etcd.ExpireLeases();
                var leaders = instances.Where(item => item.Election.IsLeader).Select(item => item.Election).ToList();
                leaders.Count.Should().BeLessThanOrEqualTo(1, "seed {0} step {1}", seed, step);

                if (leaders.Count != 1)
                {
                    continue;
                }

                var key = etcd.Find(LeaderKey);
                key.Should().NotBeNull("seed {0} step {1}", seed, step);
                key!.CreateRevision.Should().Be(leaders[0].Term!.Value);
                terms.Add(leaders[0].Term!.Value);
            }

            terms.Should().BeInAscendingOrder();
            terms.Distinct().Count().Should().BeGreaterThan(3);
        }

        [Fact]
        public void TheSystemClockIsMonotonicAndUtc()
        {
            var system = new RespOrchestratorSystemClock();
            var before = system.MonotonicMilliseconds;

            system.UtcNow.Kind.Should().Be(DateTimeKind.Utc);
            system.MonotonicMilliseconds.Should().BeGreaterThanOrEqualTo(before);
        }
    }
}