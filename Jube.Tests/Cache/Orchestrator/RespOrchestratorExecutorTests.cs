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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache.Orchestrator;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;
using Jube.Test.Cache.Orchestrator.Fakes;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    [Collection("RespOrchestrator")]
    public sealed class RespOrchestratorExecutorTests
    {
        private readonly RespOrchestratorHarness harness = new();

        private async Task<(RespOrchestratorEtcdSession Session, RespOrchestratorExecutor Executor,
            RespOrchestratorWindowTracker Tracker, RespOrchestratorSettings Settings)> CreateAsync(string name)
        {
            var settings = new RespOrchestratorSettings
            {
                InstanceName = name,
                ClusterName = harness.ClusterName
            };
            var session = new RespOrchestratorEtcdSession(harness.Etcd, harness.Clock, name, harness.ClusterName, 6);
            var tracker = new RespOrchestratorWindowTracker(harness.Clock);

            await session.RenewAsync(true, CancellationToken.None);
            await session.PublishAsync(session.Election.LeaseId!.Value, new RespObserverReport(),
                CancellationToken.None);

            return (session, new RespOrchestratorExecutor(session, tracker, harness.Clock, new TestLog()), tracker,
                settings);
        }

        private async Task SeedStateAsync(RespOrchestratorEtcdSession session)
        {
            harness.Cluster.Node(1).Killed = true;
            await session.ReadAsync(CancellationToken.None);
            await session.TryWriteStateAsync(session.Snapshot, null, new RespOrchestratorState
            {
                Formed = true,
                PrimaryNodeKey = "id1",
                PrimaryEndpoint = "node1:6379",
                PrimaryGeneration = 1
            }, CancellationToken.None);
            await session.ReadAsync(CancellationToken.None);
        }

        private static RespPlannedAction Promote(int node = 2)
        {
            return new RespPlannedAction
            {
                Kind = RespPlannedActionKind.Promote,
                NodeEndpoint = new RespNodeEndpoint($"node{node}", 6379),
                NodeKey = $"id{node}",
                PrimaryNodeKey = "id1",
                EventTypeId = RespOrchestratorEventType.FailoverStarted,
                CandidateOffset = 900,
                LastPrimaryOffset = 1000
            };
        }

        private Task<RespExecutionOutcome> ExecuteAsync(RespOrchestratorExecutor executor,
            RespOrchestratorSnapshot snapshot, RespOrchestratorSettings settings, RespPlannedAction action)
        {
            var observation = new RespTopologyObservation
            {
                TopologyKind = RespOrchestratorTopologyKind.GarnetCluster,
                Nodes = [.. harness.Cluster.Nodes.Select(node => harness.Cluster.Observe("x", node.Endpoint))]
            };

            return executor.ExecuteAsync(action, observation, snapshot,
                new FakeRespTopologyAdmin(harness.Cluster, settings.InstanceName), settings, CancellationToken.None);
        }

        [Fact]
        public async Task APromotionWritesTheIntentIssuesTheCommandAndCapturesTheEventAsync()
        {
            var (session, executor, _, settings) = await CreateAsync("app1");
            await SeedStateAsync(session);

            var outcome = await ExecuteAsync(executor, session.Snapshot, settings, Promote());

            outcome.Should().Be(RespExecutionOutcome.Done);
            harness.Cluster.Issued("promote").Should().ContainSingle();
            harness.State!.Intent.TargetNodeKey.Should().Be("id2");
            harness.Events.Should().ContainSingle().Which.EstimatedLossBytes.Should().Be(100);
        }

        [Fact]
        public async Task NoCommandPastTheDeadlineAsync()
        {
            var (session, executor, _, settings) = await CreateAsync("app1");
            await SeedStateAsync(session);
            harness.Clock.Advance(4000);

            var act = () => ExecuteAsync(executor, session.Snapshot, settings, Promote());

            await act.Should().ThrowAsync<LeadershipLostException>();
            harness.Cluster.Commands.Should().BeEmpty();
            harness.State!.Intent.Should().BeNull();
        }

        [Fact]
        public async Task NoPromotionWithoutItsOwnObservationAsync()
        {
            var (session, executor, _, settings) = await CreateAsync("app1");
            await SeedStateAsync(session);

            var act = () => ExecuteAsync(executor, session.Snapshot, settings with { InstanceName = "absent" },
                Promote());

            await act.Should().ThrowAsync<LeadershipLostException>();
            harness.Cluster.Commands.Should().BeEmpty();
        }

        [Fact]
        public async Task TwoInstancesRacingAnIntentIssueOneCommandAsync()
        {
            var first = await CreateAsync("app1");
            var second = await CreateAsync("app2");
            await SeedStateAsync(first.Session);
            await second.Session.ReadAsync(CancellationToken.None);
            var stale = second.Session.Snapshot;

            await ExecuteAsync(first.Executor, first.Session.Snapshot, first.Settings, Promote());
            var act = () => ExecuteAsync(second.Executor, stale, second.Settings, Promote(3));

            await act.Should().ThrowAsync<LeadershipLostException>();
            harness.Cluster.Issued("promote").Should().ContainSingle().Which.Node.Should().Be("node2");
            harness.State!.Intent.ByInstance.Should().Be("app1");
        }

        [Fact]
        public async Task NoCommandWhenTheTargetNoLongerQualifiesAsync()
        {
            var (session, executor, _, settings) = await CreateAsync("app1");
            await SeedStateAsync(session);
            harness.Cluster.Node(2).PrimaryKey = "id3";

            var outcome = await ExecuteAsync(executor, session.Snapshot, settings, Promote());

            outcome.Should().Be(RespExecutionOutcome.PreconditionFailed);
            harness.Cluster.Commands.Should().BeEmpty();
        }

        [Theory]
        [InlineData(RespOrchestratorTopologyKind.RedisReplication, 1)]
        [InlineData(RespOrchestratorTopologyKind.GarnetCluster, 0)]
        public async Task CompletionEnsuresThePromotionOnlyForRedisAsync(RespOrchestratorTopologyKind kind, int ensured)
        {
            var cluster = new FakeRespCluster(kind, harness.Clock).Formed();
            var old = cluster.Node(1);
            var target = cluster.Node(2);
            var (session, executor, _, settings) = await CreateAsync("app1");
            await session.ReadAsync(CancellationToken.None);
            await session.TryWriteStateAsync(session.Snapshot, null, new RespOrchestratorState
            {
                Formed = true,
                PrimaryNodeKey = old.Key,
                PrimaryEndpoint = "node1:6379",
                PrimaryGeneration = 1
            }, CancellationToken.None);
            await session.ReadAsync(CancellationToken.None);
            old.Killed = true;
            var admin = new FakeRespTopologyAdmin(cluster, settings.InstanceName);
            var observation = new RespTopologyObservation
            {
                TopologyKind = kind,
                Nodes = [.. cluster.Nodes.Select(node => cluster.Observe("x", node.Endpoint))]
            };
            var promote = Promote() with { NodeKey = target.Key, PrimaryNodeKey = old.Key };

            await executor.ExecuteAsync(promote, observation, session.Snapshot, admin, settings,
                CancellationToken.None);
            await session.ReadAsync(CancellationToken.None);
            var outcome = await executor.ExecuteAsync(
                promote with { Kind = RespPlannedActionKind.CompletePromotion, EventTypeId = null }, observation,
                session.Snapshot, admin, settings, CancellationToken.None);

            outcome.Should().Be(RespExecutionOutcome.Done);
            cluster.Issued("promote").Should().ContainSingle().Which.Node.Should().Be("node2");
            cluster.Issued("ensure").Select(item => item.Node).Should()
                .Equal(Enumerable.Repeat("node2", ensured));
        }

        [Fact]
        public async Task ADemotionIsRefusedUnlessTheStatePrimaryIsStillPrimaryAsync()
        {
            var (session, executor, _, settings) = await CreateAsync("app1");
            await SeedStateAsync(session);

            var outcome = await ExecuteAsync(executor, session.Snapshot, settings, new RespPlannedAction
            {
                Kind = RespPlannedActionKind.DemoteStalePrimary,
                NodeEndpoint = new RespNodeEndpoint("node2", 6379),
                NodeKey = "id2",
                PrimaryEndpoint = new RespNodeEndpoint("node1", 6379),
                PrimaryNodeKey = "id1",
                EventTypeId = RespOrchestratorEventType.StalePrimaryDemoted
            });

            outcome.Should().Be(RespExecutionOutcome.PreconditionFailed);
            harness.Cluster.Commands.Should().BeEmpty();
            harness.Events.Should().BeEmpty();
        }
    }
}