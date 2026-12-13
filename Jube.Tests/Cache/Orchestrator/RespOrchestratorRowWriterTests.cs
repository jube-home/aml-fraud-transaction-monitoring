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
using Jube.BackgroundJobs;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;
using Jube.Engine.Observability.RespHighAvailability;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RespOrchestratorRowWriterTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly string cluster = $"zz-{Guid.NewGuid():N}";
        private readonly List<RespOrchestratorEventRecord> queued = [];
        private DateTime time = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        private IReadOnlyList<RespNodeStatusSample> samples = [];
        private RespQuorumEvaluation? quorum;

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.RespOrchestratorQuorum.Where(w => w.ClusterName == cluster).DeleteAsync();
            await dbContext.RespOrchestratorStatus.Where(w => w.ClusterName == cluster).DeleteAsync();
            await dbContext.RespOrchestratorEvent.Where(w => w.ClusterName == cluster).DeleteAsync();
        }

        private RespOrchestratorRowWriter Writer()
        {
            return new RespOrchestratorRowWriter(() => quorum!, () => samples, () => new RespOrchestratorSettings(),
                () => fx.ConnectionString, TestLog.NoOp, new BackgroundJobRegistry(),
                () =>
                {
                    var drained = queued.ToList();
                    queued.Clear();

                    return drained;
                }, () => time);
        }

        private RespQuorumEvaluation Quorum(bool enabled = true, bool leader = false,
            RespOrchestratorTopologyKind kind = RespOrchestratorTopologyKind.GarnetCluster)
        {
            return new RespQuorumEvaluation
            {
                CreatedDate = time,
                Instance = "instance",
                ClusterName = cluster,
                Enabled = enabled,
                TopologyKindId = kind,
                ModeId = RespOrchestratorMode.Act,
                IsLeader = leader,
                PrimaryEndpoint = "node1:6379",
                QuorumStateId = RespOrchestratorQuorumState.Healthy
            };
        }

        private async Task<int> QuorumRowsAsync()
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.RespOrchestratorQuorum.CountAsync(w => w.ClusterName == cluster);
        }

        [Fact]
        public async Task AQuorumRowIsWrittenAtOnceOnAChangeAndOtherwiseEachSampleIntervalAsync()
        {
            var writer = Writer();
            quorum = Quorum();

            await writer.FlushAsync(CancellationToken.None);
            time = time.AddSeconds(1);
            quorum = Quorum();
            await writer.FlushAsync(CancellationToken.None);

            (await QuorumRowsAsync()).Should().Be(1);

            quorum = Quorum() with { QuorumStateId = RespOrchestratorQuorumState.Lost };
            await writer.FlushAsync(CancellationToken.None);

            (await QuorumRowsAsync()).Should().Be(2);

            time = time.AddSeconds(15);
            quorum = quorum! with { CreatedDate = time };
            await writer.FlushAsync(CancellationToken.None);

            (await QuorumRowsAsync()).Should().Be(3);
        }

        [Theory]
        [InlineData(RespOrchestratorTopologyKind.GarnetCluster, 1)]
        [InlineData(RespOrchestratorTopologyKind.RedisReplication, 1)]
        [InlineData(RespOrchestratorTopologyKind.SingleNode, 0)]
        [InlineData(RespOrchestratorTopologyKind.SentinelManaged, 0)]
        public async Task ASwitchedOffInstanceWritesARowOnlyForAStoreItCouldManageAsync(
            RespOrchestratorTopologyKind kind, int rows)
        {
            var writer = Writer();
            quorum = Quorum(false, kind: kind);
            time = time.AddHours(1);

            await writer.FlushAsync(CancellationToken.None);

            (await QuorumRowsAsync()).Should().Be(rows);
        }

        [Fact]
        public async Task AnEvaluationThatHasStoppedAdvancingIsNotRepeatedAsHealthyAsync()
        {
            var writer = Writer();
            quorum = Quorum();
            time = time.AddMinutes(1);

            await writer.FlushAsync(CancellationToken.None);

            (await QuorumRowsAsync()).Should().Be(0);
        }

        [Fact]
        public async Task NodeStatusRowsAreWrittenOnlyByTheLeaderAndOncePerIntervalAsync()
        {
            var writer = Writer();
            samples =
            [
                new RespNodeStatusSample
                {
                    Instance = "instance", ClusterName = cluster, NodeEndpoint = "node1:6379", NodeKey = "key",
                    RoleId = RespOrchestratorNodeRole.Primary, Reachable = true, Term = 3, Generation = 1,
                    ReplicationOffset = 10, LagBytes = 0, PrimaryLinkUp = true
                }
            ];
            quorum = Quorum();
            await writer.FlushAsync(CancellationToken.None);

            await using var dbContext = fx.GetDbContext();
            var rows = dbContext.RespOrchestratorStatus.Where(w => w.ClusterName == cluster);

            (await rows.CountAsync()).Should().Be(0);

            quorum = Quorum(leader: true);
            await writer.FlushAsync(CancellationToken.None);
            await writer.FlushAsync(CancellationToken.None);

            (await rows.CountAsync()).Should().Be(1);

            time = time.AddSeconds(30);
            quorum = Quorum(leader: true);
            await writer.FlushAsync(CancellationToken.None);

            (await rows.CountAsync()).Should().Be(2);
        }

        [Fact]
        public async Task QueuedEventsAreWrittenWithEveryColumnAndLongTextCutToTheColumnAsync()
        {
            queued.Add(new RespOrchestratorEventRecord
            {
                OccurredDate = time,
                Instance = new string('i', 300),
                ClusterName = cluster,
                Term = 7,
                EventTypeId = RespOrchestratorEventType.FailoverCompleted,
                NodeEndpoint = new string('n', 300),
                NodeKey = new string('k', 300),
                PreviousValue = new string('p', 300),
                NewValue = new string('v', 300),
                ReasonId = RespOrchestratorWithheldReason.Cooldown,
                PartyId = RespOrchestratorQuorumParty.Etcd,
                EvidenceId = RespOrchestratorEvidence.Hard,
                DegradedQuorum = true,
                CandidateOffset = 1,
                LastPrimaryOffset = 2,
                EstimatedLossBytes = 3,
                Detail = new string('d', 3000)
            });

            await Writer().FlushAsync(CancellationToken.None);

            await using var dbContext = fx.GetDbContext();
            var row = await dbContext.RespOrchestratorEvent.SingleAsync(w => w.ClusterName == cluster);

            row.Instance.Should().HaveLength(255);
            row.NodeEndpoint.Should().HaveLength(255);
            row.NodeKey.Should().HaveLength(255);
            row.PreviousValue.Should().HaveLength(255);
            row.NewValue.Should().HaveLength(255);
            row.Detail.Should().HaveLength(2048);
            row.Should().BeEquivalentTo(new
            {
                Term = 7L,
                EventTypeId = (int)RespOrchestratorEventType.FailoverCompleted,
                ReasonId = (int)RespOrchestratorWithheldReason.Cooldown,
                PartyId = (int)RespOrchestratorQuorumParty.Etcd,
                EvidenceId = (int)RespOrchestratorEvidence.Hard,
                DegradedQuorum = true,
                CandidateOffset = 1L,
                LastPrimaryOffset = 2L,
                EstimatedLossBytes = 3L
            });
        }

        [Fact]
        public async Task EventsAreKeptAndWrittenLaterWhenTheDatabaseCannotBeReachedAsync()
        {
            const string unreachable = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1";
            var reachable = false;
            var writer = new RespOrchestratorRowWriter(() => null!, () => [], () => new RespOrchestratorSettings(),
                // ReSharper disable once AccessToModifiedClosure
                () => reachable ? fx.ConnectionString : unreachable, TestLog.NoOp, new BackgroundJobRegistry(),
                () =>
                {
                    var drained = queued.ToList();
                    queued.Clear();

                    return drained;
                }, () => time);

            queued.Add(new RespOrchestratorEventRecord
            {
                OccurredDate = time, ClusterName = cluster, EventTypeId = RespOrchestratorEventType.QuorumLost
            });

            var failing = () => writer.FlushAsync(CancellationToken.None);

            await failing.Should().ThrowAsync<Exception>();

            reachable = true;

            (await writer.FlushAsync(CancellationToken.None)).Should().Be(1);
        }
    }
}
