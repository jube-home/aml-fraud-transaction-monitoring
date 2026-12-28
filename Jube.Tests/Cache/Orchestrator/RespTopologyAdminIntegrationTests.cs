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
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;
using Jube.Cache.Orchestrator.Topology;
using Jube.Data.Repository.Models;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Service")]
    public sealed class RespTopologyAdminIntegrationTests
    {
        private const string SentinelMasterName = "resp-orchestrator-test";
        private static readonly TimeSpan convergence = TimeSpan.FromSeconds(30);
        private static CancellationToken Token => CancellationToken.None;

        [FactIfRespOrchestratorGarnet]
        public async Task GarnetClusterIsFormedAttachedPromotedRepairedAndHardenedAsync()
        {
            var settings = Settings(FactIfRespOrchestratorGarnetAttribute.Variable);
            using var raw = await RespAdminConnection.ConnectAsync(settings, Token);

            var creation = await RespTopologyAdminFactory.CreateAsync(settings, Token);
            using var admin = creation.Admin;

            creation.Detection.Should().Be(new RespTopologyDetection(RespOrchestratorTopologyKind.GarnetCluster,
                RespOrchestratorMode.Act, RespTopologyConcern.None));
            admin.Kind.Should().Be(RespOrchestratorTopologyKind.GarnetCluster);
            creation.ConfiguredEndpoints.Should().HaveCount(4, "three nodes form the cluster and one is spare");

            var first = creation.ConfiguredEndpoints[0];
            var second = creation.ConfiguredEndpoints[1];
            var third = creation.ConfiguredEndpoints[2];
            var spare = creation.ConfiguredEndpoints[3];

            foreach (var endpoint in creation.ConfiguredEndpoints)
            {
                var fresh = await admin.ObserveAsync(endpoint, Token);
                fresh.Reachable.Should().BeTrue();
                fresh.IsPrimary.Should().BeTrue();
                fresh.OwnsData.Should().BeFalse("the nodes must be freshly started");
                fresh.Generation.Should().Be(0);
                fresh.KnownNodes.Should().ContainSingle("the nodes must be freshly started");
            }

            await admin.RestoreOwnershipAsync(spare, Token);
            (await UntilAsync(admin, spare, node => node.OwnsData)).Generation.Should().Be(0);
            await admin.RestoreOwnershipAsync(spare, Token);

            await admin.HardenGenerationAsync(spare, Token);
            var hardened = await UntilAsync(admin, spare, node => node.Generation > 0);
            await admin.HardenGenerationAsync(spare, Token);
            (await admin.ObserveAsync(spare, Token)).Generation.Should().Be(hardened.Generation);
            await raw.CommandAsync(spare, "CLUSTER", ["RESET", "HARD"], Token);

            await admin.FormAsync(first, Token);
            await admin.FormAsync(first, Token);

            var formed = await UntilAsync(admin, first, node => node.OwnsData);
            formed.Generation.Should().Be(1);

            foreach (var node in new[] { second, third })
            {
                await admin.MeetAsync(first, node, Token);
                await admin.MeetAsync(first, node, Token);
            }

            await UntilAsync(admin, first, node => node.KnownNodes.Count == 3);
            var secondKey = (await admin.ObserveAsync(second, Token)).NodeKey;
            await UntilAsync(admin, third, node => node.KnownNodes.Any(known => known.NodeKey == secondKey));
            await UntilAsync(admin, third, node => node.KnownNodes.Any(known => known.NodeKey == formed.NodeKey));

            await AttachUntilLinkedAsync(admin, third, second, secondKey);

            foreach (var node in new[] { third, second })
            {
                await UntilAsync(admin, node,
                    observed => observed.KnownNodes.Any(known => known.NodeKey == formed.NodeKey));
                await AttachUntilLinkedAsync(admin, node, first, formed.NodeKey);
                await admin.AttachReplicaAsync(node, first, formed.NodeKey, Token);
                var attached = await UntilAsync(admin, node, observed => IsLinkedReplicaOf(observed, formed.NodeKey));
                attached.ReplicationOffset.Should().NotBeNull();
                attached.OwnsData.Should().BeFalse();
            }

            await admin.AbortPromotionAsync(first, Token);
            await admin.AbortPromotionAsync(second, Token);
            IsLinkedReplicaOf(await admin.ObserveAsync(second, Token), formed.NodeKey).Should().BeTrue();

            var promoted = await PromoteUntilPrimaryAsync(admin, second);
            promoted.Generation.Should().BeGreaterThan(1);
            await admin.PromoteAsync(second, Token);
            await admin.AbortPromotionAsync(second, Token);

            await admin.DemoteAsync(first, second, Token);
            await UntilAsync(admin, first, node => !node.OwnsData);
            await AttachUntilLinkedAsync(admin, third, second, promoted.NodeKey);
            await AttachUntilLinkedAsync(admin, first, second, promoted.NodeKey);

            await admin.MeetAsync(second, spare, Token);
            var ghost = (await admin.ObserveAsync(spare, Token)).NodeKey;
            await UntilAsync(admin, second, node => node.KnownNodes.Any(known => known.NodeKey == ghost));
            await UntilAsync(admin, spare, node => node.KnownNodes.Count == 4);
            await raw.CommandAsync(spare, "CLUSTER", ["RESET", "HARD"], Token);

            var wiped = await UntilAsync(admin, spare, node => node.NodeKey != ghost);

            foreach (var node in new[] { first, second, third })
            {
                await admin.ForgetAsync(node, ghost, Token);
                await admin.ForgetAsync(node, ghost, Token);
            }

            await UntilAsync(admin, second, node => node.KnownNodes.All(known => known.NodeKey != ghost));
            await admin.MeetAsync(second, spare, Token);
            await UntilAsync(admin, spare, node => node.KnownNodes.Any(known => known.NodeKey == promoted.NodeKey));
            await UntilAsync(admin, second, node => node.KnownNodes.Any(known => known.NodeKey == wiped.NodeKey));
            await AttachUntilLinkedAsync(admin, spare, second, promoted.NodeKey);

            (await admin.DetectExternalManagerAsync(second, Token)).Should().BeFalse();
        }

        [FactIfRespOrchestratorRedis]
        public async Task RedisReplicationIsAttachedPromotedAndDemotedAsync()
        {
            var settings = Settings(FactIfRespOrchestratorRedisAttribute.Variable);
            using var raw = await RespAdminConnection.ConnectAsync(settings, Token);
            await ResetRedisAsync(raw);

            var creation = await RespTopologyAdminFactory.CreateAsync(settings, Token);
            using var admin = creation.Admin;

            creation.Detection.Should().Be(new RespTopologyDetection(RespOrchestratorTopologyKind.RedisReplication,
                RespOrchestratorMode.ObserveOnly, RespTopologyConcern.None));
            admin.Kind.Should().Be(RespOrchestratorTopologyKind.RedisReplication);

            var first = creation.ConfiguredEndpoints[0];
            var second = creation.ConfiguredEndpoints[1];
            var third = creation.ConfiguredEndpoints[2];

            var fresh = await admin.ObserveAsync(first, Token);
            fresh.Reachable.Should().BeTrue();
            fresh.IsPrimary.Should().BeTrue();
            fresh.OwnsData.Should().BeFalse();
            fresh.NodeKey.Should().Be(first.ToString());
            fresh.Generation.Should().BeNull();

            await admin.FormAsync(first, Token);

            foreach (var node in new[] { second, third })
            {
                await admin.AttachReplicaAsync(node, first, first.ToString(), Token);
                await admin.AttachReplicaAsync(node, first, first.ToString(), Token);
                var attached = await UntilAsync(admin, node,
                    observed => IsLinkedReplicaOf(observed, first.ToString()));
                attached.ReplicationOffset.Should().NotBeNull();
                attached.OwnsData.Should().BeFalse();
            }

            await UntilAsync(admin, first, node => node.OwnsData);

            await admin.AbortPromotionAsync(second, Token);
            await admin.PromoteAsync(second, Token);
            await admin.PromoteAsync(second, Token);
            await admin.AbortPromotionAsync(second, Token);
            await UntilAsync(admin, second, node => node is { IsPrimary: true, OwnsData: true });
            (await raw.CommandAsync(second, "GET", ["__Booksleeve_TieBreak"], Token)).ToString()
                .Should().Be(second.ToString());

            await admin.DemoteAsync(first, second, Token);
            await UntilAsync(admin, first, node => IsLinkedReplicaOf(node, second.ToString()));
            await admin.AttachReplicaAsync(third, second, second.ToString(), Token);
            await UntilAsync(admin, third, node => IsLinkedReplicaOf(node, second.ToString()));

            await admin.MeetAsync(second, third, Token);
            await admin.ForgetAsync(second, third.ToString(), Token);
            await admin.RestoreOwnershipAsync(second, Token);
            await admin.HardenGenerationAsync(second, Token);
            (await admin.DetectExternalManagerAsync(second, Token)).Should().BeFalse();

            await ResetRedisAsync(raw);
        }

        [FactIfRespOrchestratorRedis]
        public async Task RedisTieBreakerRefusedAtPromotionIsWrittenAfterwardsAsync()
        {
            var settings = Settings(FactIfRespOrchestratorRedisAttribute.Variable);
            using var raw = await RespAdminConnection.ConnectAsync(settings, Token);
            await ResetRedisAsync(raw);

            var creation = await RespTopologyAdminFactory.CreateAsync(settings, Token);
            using var admin = creation.Admin;
            var first = creation.ConfiguredEndpoints[0];
            var second = creation.ConfiguredEndpoints[1];
            var third = creation.ConfiguredEndpoints[2];

            foreach (var node in new[] { second, third })
            {
                await admin.AttachReplicaAsync(node, first, first.ToString(), Token);
                await UntilAsync(admin, node, observed => IsLinkedReplicaOf(observed, first.ToString()));
            }

            await raw.CommandAsync(second, "CONFIG", ["SET", "min-replicas-to-write", "1"], Token);

            try
            {
                await admin.Invoking(refused => refused.PromoteAsync(second, Token))
                    .Should().ThrowAsync<RespNodeCommandException>();
                (await admin.ObserveAsync(second, Token)).IsPrimary.Should().BeTrue();
                (await ReadTieBreakerAsync(raw, second)).Should().NotBe(second.ToString());
                await admin.Invoking(refused => refused.PromoteAsync(second, Token))
                    .Should().ThrowAsync<RespNodeCommandException>("the key is still not written");
            }
            finally
            {
                await raw.CommandAsync(second, "CONFIG", ["SET", "min-replicas-to-write", "0"], Token);
            }

            await admin.AttachReplicaAsync(third, second, second.ToString(), Token);
            (await ReadTieBreakerAsync(raw, second)).Should().Be(second.ToString());

            await raw.CommandAsync(second, "DEL", ["__Booksleeve_TieBreak"], Token);
            await admin.PromoteAsync(second, Token);
            (await ReadTieBreakerAsync(raw, second)).Should().Be(second.ToString());

            await ResetRedisAsync(raw);
        }

        private static async Task<string> ReadTieBreakerAsync(RespAdminConnection raw, RespNodeEndpoint endpoint)
        {
            return (await raw.CommandAsync(endpoint, "GET", ["__Booksleeve_TieBreak"], Token)).ToString();
        }

        [FactIfRespOrchestratorSentinel]
        public async Task SentinelWatchingTheRedisPrimaryIsDetectedAndRefusedAsync()
        {
            var settings = Settings(FactIfRespOrchestratorRedisAttribute.Variable);
            var sentinelSettings = Settings(FactIfRespOrchestratorSentinelAttribute.Variable);
            using var raw = await RespAdminConnection.ConnectAsync(settings, Token);
            await using var sentinelMultiplexer = await ConnectionMultiplexer.SentinelConnectAsync(
                ConfigurationOptions.Parse(sentinelSettings.RespConnectionString + ",allowAdmin=true"));
            await ResetRedisAsync(raw);

            var primary = raw.ConfiguredEndpoints[0];
            var watcher = sentinelSettings.RespConnectionString;
            var sentinel = sentinelMultiplexer.GetServer(sentinelMultiplexer.GetEndPoints()[0]);
            var password = ConfigurationOptions.Parse(settings.RespConnectionString).Password;

            await sentinel.ExecuteAsync("SENTINEL", "MONITOR", SentinelMasterName, primary.Host,
                primary.Port.ToString(), "1");

            try
            {
                if (!string.IsNullOrEmpty(password))
                {
                    await sentinel.ExecuteAsync("SENTINEL", "SET", SentinelMasterName, "auth-pass", password);
                }

                var watched = await RespTopologyAdminFactory.CreateAsync(settings, Token);
                using var observer = watched.Admin;
                var timer = Stopwatch.StartNew();

                while (!await observer.DetectExternalManagerAsync(primary, Token))
                {
                    timer.Elapsed.Should().BeLessThan(convergence);
                    await Task.Delay(100, Token);
                }

                var creation = await RespTopologyAdminFactory.CreateAsync(settings, Token);
                using var admin = creation.Admin;

                creation.Detection.Should().Be(new RespTopologyDetection(RespOrchestratorTopologyKind.SentinelManaged,
                    RespOrchestratorMode.Refused, RespTopologyConcern.ExternalManager));
                admin.Kind.Should().Be(RespOrchestratorTopologyKind.SentinelManaged);
                (await admin.ObserveAsync(primary, Token)).Reachable.Should().BeTrue();
                await admin.Invoking(refused => refused.PromoteAsync(primary, Token))
                    .Should().ThrowAsync<RespNodeCommandException>();

                var named = await RespTopologyAdminFactory.CreateAsync(
                    settings with { RespConnectionString = $"{watcher},serviceName={SentinelMasterName}" }, Token);
                using var namedAdmin = named.Admin;
                named.Detection.Mode.Should().Be(RespOrchestratorMode.Refused);
            }
            finally
            {
                await sentinel.ExecuteAsync("SENTINEL", "REMOVE", SentinelMasterName);
            }
        }

        [FactIfRespOrchestratorRedisLoopback]
        public Task RedisConfiguredByNameAndReportingAnAddressNamesTheConfiguredEndpointAsync()
        {
            return AssertPrimaryNodeKeyIsConfiguredFormAsync("localhost", "127.0.0.1");
        }

        [FactIfRespOrchestratorRedisLoopback]
        public Task RedisConfiguredByAddressAndReportingANameNamesTheConfiguredEndpointAsync()
        {
            return AssertPrimaryNodeKeyIsConfiguredFormAsync("127.0.0.1", "localhost");
        }

        private static async Task AssertPrimaryNodeKeyIsConfiguredFormAsync(string configuredHost,
            string reportedHost)
        {
            var values = Environment.GetEnvironmentVariable(FactIfRespOrchestratorRedisLoopbackAttribute.Variable)!
                .Split(',');
            var settings = new RespOrchestratorSettings
            {
                RespConnectionString =
                    $"{configuredHost}:{values[0]},{configuredHost}:{values[1]},password={values[2]}",
                ProbeTimeoutMilliseconds = 2000,
                CommandTimeoutMilliseconds = 5000
            };
            using var raw = await RespAdminConnection.ConnectAsync(settings, Token);
            await ResetRedisAsync(raw);

            var creation = await RespTopologyAdminFactory.CreateAsync(settings, Token);
            using var admin = creation.Admin;
            var primary = creation.ConfiguredEndpoints[0];
            var replica = creation.ConfiguredEndpoints[1];

            await raw.CommandAsync(replica, "REPLICAOF", [reportedHost, values[0]], Token);

            var observed = await UntilAsync(admin, replica, node => node.PrimaryLinkUp == true);
            var observedPrimary = await UntilAsync(admin, primary, node => node.OwnsData);

            (await raw.ReadReplicationAsync(replica, Token)).PrimaryHost.Should().Be(reportedHost);
            observedPrimary.NodeKey.Should().Be($"{configuredHost}:{values[0]}");
            observed.PrimaryNodeKey.Should().Be(observedPrimary.NodeKey);

            await ResetRedisAsync(raw);
        }

        [Fact]
        public async Task AnUnreachableNodeIsObservedAndDetectedWithoutThrowingAsync()
        {
            var settings = new RespOrchestratorSettings { RespConnectionString = "127.0.0.1:1" };

            var creation = await RespTopologyAdminFactory.CreateAsync(settings, Token);
            using var admin = creation.Admin;
            var endpoint = creation.ConfiguredEndpoints.Single();

            var observation = await admin.ObserveAsync(endpoint, Token);

            observation.Reachable.Should().BeFalse();
            observation.Endpoint.Should().Be(endpoint);
            creation.Detection.Kind.Should().Be(RespOrchestratorTopologyKind.Unknown);
            (await admin.DetectExternalManagerAsync(endpoint, Token)).Should().BeFalse();
            (await admin.ObserveAsync(new RespNodeEndpoint("127.0.0.1", 2), Token)).Reachable.Should().BeFalse();
            await admin.Invoking(refused => refused.PromoteAsync(endpoint, Token))
                .Should().ThrowAsync<RespNodeCommandException>();
        }

        private static RespOrchestratorSettings Settings(string variable)
        {
            return new RespOrchestratorSettings
            {
                RespConnectionString = Environment.GetEnvironmentVariable(variable),
                ProbeTimeoutMilliseconds = 2000,
                CommandTimeoutMilliseconds = 5000
            };
        }

        private static bool IsLinkedReplicaOf(RespNodeObservation node, string primaryNodeKey)
        {
            return node is { Reachable: true, IsPrimary: false, PrimaryLinkUp: true }
                   && node.PrimaryNodeKey == primaryNodeKey;
        }

        private static async Task<RespNodeObservation> UntilAsync(IRespTopologyAdmin admin, RespNodeEndpoint endpoint,
            Func<RespNodeObservation, bool> condition)
        {
            var timer = Stopwatch.StartNew();
            var observation = await admin.ObserveAsync(endpoint, Token);

            while (!(observation.Reachable && condition(observation)))
            {
                timer.Elapsed.Should().BeLessThan(convergence, "{0} was last observed as {1}", endpoint, observation);
                await Task.Delay(100, Token);
                observation = await admin.ObserveAsync(endpoint, Token);
            }

            return observation;
        }

        private static async Task<RespNodeObservation> PromoteUntilPrimaryAsync(IRespTopologyAdmin admin,
            RespNodeEndpoint candidate)
        {
            var timer = Stopwatch.StartNew();
            var observation = await admin.ObserveAsync(candidate, Token);

            while (observation is not { IsPrimary: true, OwnsData: true })
            {
                timer.Elapsed.Should().BeLessThan(convergence, "{0} was last observed as {1}", candidate, observation);

                if (observation is { Reachable: true, IsPrimary: false }
                    && observation.PromotionState != RespPromotionState.InProgress)
                {
                    await admin.PromoteAsync(candidate, Token);
                }

                await Task.Delay(500, Token);
                observation = await admin.ObserveAsync(candidate, Token);
            }

            return observation;
        }

        private static async Task AttachUntilLinkedAsync(IRespTopologyAdmin admin, RespNodeEndpoint replica,
            RespNodeEndpoint primary, string primaryNodeKey)
        {
            var timer = Stopwatch.StartNew();
            var observation = await admin.ObserveAsync(replica, Token);

            while (!IsLinkedReplicaOf(observation, primaryNodeKey))
            {
                timer.Elapsed.Should().BeLessThan(convergence, "{0} was last observed as {1}", replica, observation);

                if (observation.Reachable && observation.PrimaryNodeKey != primaryNodeKey)
                {
                    try
                    {
                        await admin.AttachReplicaAsync(replica, primary, primaryNodeKey, Token);
                    }
                    // codeql[cs/empty-catch-block]
                    catch (RespNodeCommandException) when (timer.Elapsed < convergence)
                    {
                    }
                }

                await Task.Delay(1000, Token);
                observation = await admin.ObserveAsync(replica, Token);
            }
        }

        private static async Task ResetRedisAsync(RespAdminConnection raw)
        {
            IReadOnlyList<RespNodeEndpoint> endpoints = raw.ConfiguredEndpoints;

            foreach (var endpoint in endpoints)
            {
                await raw.CommandAsync(endpoint, "REPLICAOF", ["NO", "ONE"], Token);
            }

            foreach (var endpoint in endpoints)
            {
                await raw.CommandAsync(endpoint, "FLUSHALL", [], Token);
            }

            await Task.Delay(500, Token);
        }
    }
}