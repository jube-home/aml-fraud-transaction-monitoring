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

using System.Diagnostics;
using System.Globalization;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;
using StackExchange.Redis;

namespace Jube.Cache.Orchestrator.Topology
{
    public sealed class GarnetClusterTopologyAdmin(RespAdminConnection connection, RespOrchestratorTopologyKind kind)
        : IRespTopologyAdmin
    {
        private const int FirstSlot = 0;
        private const int LastSlot = 16383;
        private const int AbortPollMilliseconds = 50;

        public RespOrchestratorTopologyKind Kind => kind;

        public async Task<RespNodeObservation> ObserveAsync(RespNodeEndpoint endpoint, CancellationToken token)
        {
            try
            {
                var ping = connection.ProbeAsync(endpoint, "PING", [], token);
                var identity = connection.ProbeAsync(endpoint, "CLUSTER", ["MYID"], token);
                var nodes = ReadNodesAsync(endpoint, token);
                var replication = connection.ReadReplicationAsync(endpoint, token);

                await Task.WhenAll(ping, identity, nodes, replication).ConfigureAwait(false);

                var nodeKey = (await identity.ConfigureAwait(false)).ToString();
                var known = await nodes.ConfigureAwait(false);
                var info = await replication.ConfigureAwait(false);
                var self = known.FirstOrDefault(node => node.NodeKey == nodeKey);

                if (string.IsNullOrEmpty(nodeKey) || self == null)
                {
                    return Unreachable(endpoint);
                }

                return new RespNodeObservation
                {
                    Endpoint = endpoint,
                    Reachable = true,
                    NodeKey = nodeKey,
                    IsPrimary = info.IsPrimary,
                    OwnsData = self.OwnsData,
                    PrimaryNodeKey = info.IsPrimary ? null : self.PrimaryNodeKey,
                    Generation = self.Generation,
                    ReplicationOffset = info.ReplicationOffset,
                    PrimaryLinkUp = info.PrimaryLinkUp,
                    PromotionState = info.PromotionState,
                    KnownNodes = known
                };
            }
            catch (RespNodeCommandException)
            {
                return Unreachable(endpoint);
            }
        }

        public async Task FormAsync(RespNodeEndpoint primary, CancellationToken token)
        {
            EnsureManaged("CLUSTER ADDSLOTSRANGE", primary);

            var self = await ReadSelfAsync(primary, token).ConfigureAwait(false);

            if (self.OwnsData)
            {
                return;
            }

            if (self.Generation == 0)
            {
                await ClusterAsync(primary, ["SET-CONFIG-EPOCH", "1"], token).ConfigureAwait(false);
            }

            await AddAllSlotsAsync(primary, token).ConfigureAwait(false);
        }

        public async Task PromoteAsync(RespNodeEndpoint candidate, CancellationToken token)
        {
            EnsureManaged("CLUSTER FAILOVER", candidate);

            try
            {
                await ClusterAsync(candidate, ["FAILOVER", "FORCE"], token).ConfigureAwait(false);
            }
            catch (RespNodeCommandException)
            {
                var replication = await connection.ReadReplicationAsync(candidate, token).ConfigureAwait(false);

                if (replication.IsPrimary)
                {
                    return;
                }

                if (replication.PromotionState != RespPromotionState.InProgress)
                {
                    throw;
                }

                await RestartPromotionAsync(candidate, token).ConfigureAwait(false);
            }
        }

        public async Task AbortPromotionAsync(RespNodeEndpoint target, CancellationToken token)
        {
            EnsureManaged("CLUSTER FAILOVER", target);

            try
            {
                await ClusterAsync(target, ["FAILOVER", "ABORT"], token).ConfigureAwait(false);
            }
            catch (RespNodeCommandException)
            {
                var replication = await connection.ReadReplicationAsync(target, token).ConfigureAwait(false);

                if (replication.PromotionState == RespPromotionState.InProgress)
                {
                    throw;
                }
            }
        }

        public async Task AttachReplicaAsync(RespNodeEndpoint replica, RespNodeEndpoint primary, string primaryNodeKey,
            CancellationToken token)
        {
            EnsureManaged("CLUSTER REPLICATE", replica);

            var self = await ReadSelfAsync(replica, token).ConfigureAwait(false);

            if (IsReplicaOf(self, primaryNodeKey))
            {
                return;
            }

            if (!self.IsPrimary)
            {
                await connection.CommandAsync(replica, "REPLICAOF", ["NO", "ONE"], token).ConfigureAwait(false);
            }

            try
            {
                await ClusterAsync(replica, ["REPLICATE", primaryNodeKey], token).ConfigureAwait(false);
            }
            catch (RespNodeCommandException ex)
            {
                var current = await ReadSelfAsync(replica, token).ConfigureAwait(false);

                if (!IsReplicaOf(current, primaryNodeKey) && !IsAlreadyReplicaReply(ex, primaryNodeKey))
                {
                    throw;
                }
            }
        }

        public Task MeetAsync(RespNodeEndpoint primary, RespNodeEndpoint node, CancellationToken token)
        {
            EnsureManaged("CLUSTER MEET", primary);

            return ClusterAsync(primary, ["MEET", node.Host, node.Port.ToString(CultureInfo.InvariantCulture)], token);
        }

        public async Task ForgetAsync(RespNodeEndpoint on, string nodeKey, CancellationToken token)
        {
            EnsureManaged("CLUSTER FORGET", on);

            try
            {
                await ClusterAsync(on, ["FORGET", nodeKey], token).ConfigureAwait(false);
            }
            catch (RespNodeCommandException)
            {
                var known = await ReadNodesAsync(on, token).ConfigureAwait(false);

                if (known.Count == 0 || known.Any(node => node.NodeKey == nodeKey))
                {
                    throw;
                }
            }
        }

        public async Task RestoreOwnershipAsync(RespNodeEndpoint primary, CancellationToken token)
        {
            EnsureManaged("CLUSTER ADDSLOTSRANGE", primary);

            var self = await ReadSelfAsync(primary, token).ConfigureAwait(false);

            if (!self.OwnsData)
            {
                await AddAllSlotsAsync(primary, token).ConfigureAwait(false);
            }
        }

        public async Task HardenGenerationAsync(RespNodeEndpoint primary, CancellationToken token)
        {
            EnsureManaged("CLUSTER BUMPEPOCH", primary);

            var self = await ReadSelfAsync(primary, token).ConfigureAwait(false);

            if (self.Generation == 0)
            {
                await ClusterAsync(primary, ["BUMPEPOCH"], token).ConfigureAwait(false);
            }
        }

        public Task DemoteAsync(RespNodeEndpoint stalePrimary, RespNodeEndpoint primary, CancellationToken token)
        {
            return Task.CompletedTask;
        }

        public Task<bool> DetectExternalManagerAsync(RespNodeEndpoint endpoint, CancellationToken token)
        {
            return connection.HasExternalManagerAsync(endpoint, token);
        }

        public void Dispose()
        {
            connection.Dispose();
        }

        private async Task RestartPromotionAsync(RespNodeEndpoint candidate, CancellationToken token)
        {
            try
            {
                await AbortPromotionAsync(candidate, token).ConfigureAwait(false);
                await WaitForPromotionToEndAsync(candidate, token).ConfigureAwait(false);
                await ClusterAsync(candidate, ["FAILOVER", "FORCE"], token).ConfigureAwait(false);
            }
            catch (RespNodeCommandException)
            {
                var replication = await connection.ReadReplicationAsync(candidate, token).ConfigureAwait(false);

                if (!replication.IsPrimary)
                {
                    throw;
                }
            }
        }

        private async Task WaitForPromotionToEndAsync(RespNodeEndpoint candidate, CancellationToken token)
        {
            var timer = Stopwatch.StartNew();

            while (timer.Elapsed < connection.CommandTimeout)
            {
                var replication = await connection.ReadReplicationAsync(candidate, token).ConfigureAwait(false);

                if (replication.PromotionState != RespPromotionState.InProgress)
                {
                    return;
                }

                await Task.Delay(AbortPollMilliseconds, token).ConfigureAwait(false);
            }
        }

        private async Task AddAllSlotsAsync(RespNodeEndpoint primary, CancellationToken token)
        {
            try
            {
                await ClusterAsync(primary,
                [
                    "ADDSLOTSRANGE", FirstSlot.ToString(CultureInfo.InvariantCulture),
                    LastSlot.ToString(CultureInfo.InvariantCulture)
                ], token).ConfigureAwait(false);
            }
            catch (RespNodeCommandException)
            {
                var self = await ReadSelfAsync(primary, token).ConfigureAwait(false);

                if (!self.OwnsData)
                {
                    throw;
                }
            }
        }

        private static bool IsReplicaOf(RespKnownNode node, string primaryNodeKey)
        {
            return !node.IsPrimary && node.PrimaryNodeKey == primaryNodeKey;
        }

        private static bool IsAlreadyReplicaReply(RespNodeCommandException exception, string primaryNodeKey)
        {
            return exception.InnerException?.Message.Contains($"already replica of {primaryNodeKey}",
                StringComparison.OrdinalIgnoreCase) == true;
        }

        private async Task<RespKnownNode> ReadSelfAsync(RespNodeEndpoint endpoint, CancellationToken token)
        {
            var known = await ReadNodesAsync(endpoint, token).ConfigureAwait(false);

            return known.FirstOrDefault(node => node.IsSelf)
                   ?? throw new RespNodeCommandException("CLUSTER NODES", endpoint.ToString());
        }

        private async Task<IReadOnlyList<RespKnownNode>> ReadNodesAsync(RespNodeEndpoint endpoint,
            CancellationToken token)
        {
            var reply = await connection.ProbeAsync(endpoint, "CLUSTER", ["NODES"], token).ConfigureAwait(false);

            return ClusterNodesParser.Parse(reply.ToString());
        }

        private Task<RedisResult> ClusterAsync(RespNodeEndpoint endpoint, object[] arguments, CancellationToken token)
        {
            return connection.CommandAsync(endpoint, "CLUSTER", arguments, token);
        }

        private void EnsureManaged(string command, RespNodeEndpoint endpoint)
        {
            if (kind != RespOrchestratorTopologyKind.GarnetCluster)
            {
                throw new RespNodeCommandException(command, endpoint.ToString());
            }
        }

        private static RespNodeObservation Unreachable(RespNodeEndpoint endpoint)
        {
            return new RespNodeObservation { Endpoint = endpoint, Reachable = false };
        }
    }
}
