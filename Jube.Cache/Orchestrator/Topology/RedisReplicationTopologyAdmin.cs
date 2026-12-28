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

using System.Globalization;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;

namespace Jube.Cache.Orchestrator.Topology
{
    public sealed class RedisReplicationTopologyAdmin(
        RespAdminConnection connection,
        RespOrchestratorTopologyKind kind)
        : IRespTopologyAdmin
    {
        private const string TieBreakerKey = "__Booksleeve_TieBreak";
        private const int TieBreakerAttempts = 3;
        private const int TieBreakerRetryMilliseconds = 200;

        private readonly RedisPrimaryEndpointResolver resolver =
            new(connection.ConfiguredEndpoints, connection.ProbeTimeout);

        public RespOrchestratorTopologyKind Kind => kind;

        public async Task<RespNodeObservation> ObserveAsync(RespNodeEndpoint endpoint, CancellationToken token)
        {
            try
            {
                var ping = connection.ProbeAsync(endpoint, "PING", [], token);
                var replication = connection.ReadReplicationAsync(endpoint, token);
                var keys = HoldsKeysAsync(endpoint, token);

                await Task.WhenAll(ping, replication, keys).ConfigureAwait(false);

                var info = await replication.ConfigureAwait(false);
                var holdsKeys = await keys.ConfigureAwait(false);
                var primary = await resolver.ResolveAsync(info.PrimaryEndpoint, token).ConfigureAwait(false);

                return new RespNodeObservation
                {
                    Endpoint = endpoint,
                    Reachable = true,
                    NodeKey = endpoint.ToString(),
                    IsPrimary = info.IsPrimary,
                    OwnsData = info.IsPrimary && (holdsKeys || info.ConnectedReplicas > 0),
                    PrimaryNodeKey = primary?.ToString(),
                    ReplicationOffset = info.ReplicationOffset,
                    PrimaryLinkUp = info.PrimaryLinkUp,
                    PromotionState = info.PromotionState
                };
            }
            catch (RespNodeCommandException)
            {
                return new RespNodeObservation { Endpoint = endpoint, Reachable = false };
            }
        }

        public Task FormAsync(RespNodeEndpoint primary, CancellationToken token)
        {
            return Task.CompletedTask;
        }

        public async Task PromoteAsync(RespNodeEndpoint candidate, CancellationToken token)
        {
            EnsureManaged("REPLICAOF", candidate);

            try
            {
                await connection.CommandAsync(candidate, "REPLICAOF", ["NO", "ONE"], token).ConfigureAwait(false);
            }
            catch (RespNodeCommandException)
            {
                var replication = await connection.ReadReplicationAsync(candidate, token).ConfigureAwait(false);

                if (!replication.IsPrimary)
                {
                    throw;
                }
            }

            for (var attempt = 1;; attempt++)
            {
                try
                {
                    await EnsureTieBreakerAsync(candidate, token).ConfigureAwait(false);

                    return;
                }
                catch (RespNodeCommandException) when (attempt < TieBreakerAttempts)
                {
                    await Task.Delay(TieBreakerRetryMilliseconds, token).ConfigureAwait(false);
                }
            }
        }

        public Task AbortPromotionAsync(RespNodeEndpoint target, CancellationToken token)
        {
            return Task.CompletedTask;
        }

        public Task AttachReplicaAsync(RespNodeEndpoint replica, RespNodeEndpoint primary, string primaryNodeKey,
            CancellationToken token)
        {
            return ReplicaOfAsync(replica, primary, token);
        }

        public Task MeetAsync(RespNodeEndpoint primary, RespNodeEndpoint node, CancellationToken token)
        {
            return Task.CompletedTask;
        }

        public Task ForgetAsync(RespNodeEndpoint on, string nodeKey, CancellationToken token)
        {
            return Task.CompletedTask;
        }

        public Task RestoreOwnershipAsync(RespNodeEndpoint primary, CancellationToken token)
        {
            return Task.CompletedTask;
        }

        public Task HardenGenerationAsync(RespNodeEndpoint primary, CancellationToken token)
        {
            return Task.CompletedTask;
        }

        public Task DemoteAsync(RespNodeEndpoint stalePrimary, RespNodeEndpoint primary, CancellationToken token)
        {
            return ReplicaOfAsync(stalePrimary, primary, token);
        }

        public Task<bool> DetectExternalManagerAsync(RespNodeEndpoint endpoint, CancellationToken token)
        {
            return connection.HasExternalManagerAsync(endpoint, token);
        }

        public void Dispose()
        {
            connection.Dispose();
        }

        private async Task ReplicaOfAsync(RespNodeEndpoint replica, RespNodeEndpoint primary,
            CancellationToken token)
        {
            EnsureManaged("REPLICAOF", replica);

            await connection.CommandAsync(replica, "REPLICAOF",
                [primary.Host, primary.Port.ToString(CultureInfo.InvariantCulture)], token).ConfigureAwait(false);

            try
            {
                await EnsureTieBreakerAsync(primary, token).ConfigureAwait(false);
            }
            // codeql[cs/empty-catch-block]
            catch (RespNodeCommandException)
            {
            }
        }

        private async Task EnsureTieBreakerAsync(RespNodeEndpoint primary, CancellationToken token)
        {
            var current = await connection.ProbeAsync(primary, "GET", [TieBreakerKey], token).ConfigureAwait(false);

            if (current.ToString() != primary.ToString())
            {
                await connection.CommandAsync(primary, "SET", [TieBreakerKey, primary.ToString()], token)
                    .ConfigureAwait(false);
            }
        }

        private async Task<bool> HoldsKeysAsync(RespNodeEndpoint endpoint, CancellationToken token)
        {
            try
            {
                var reply = await connection.ProbeAsync(endpoint, "INFO", ["keyspace"], token).ConfigureAwait(false);

                return !KeyspaceInfoParser.TryParse(reply.ToString(), out var holdsKeys) || holdsKeys;
            }
            catch (RespNodeCommandException)
            {
                return true;
            }
        }

        private void EnsureManaged(string command, RespNodeEndpoint endpoint)
        {
            if (kind != RespOrchestratorTopologyKind.RedisReplication)
            {
                throw new RespNodeCommandException(command, endpoint.ToString());
            }
        }
    }
}