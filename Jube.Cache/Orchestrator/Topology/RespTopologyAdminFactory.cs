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

using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;

namespace Jube.Cache.Orchestrator.Topology
{
    public static class RespTopologyAdminFactory
    {
        public static async Task<RespTopologyAdminCreation> CreateAsync(RespOrchestratorSettings settings,
            CancellationToken token)
        {
            var connection = await RespAdminConnection.ConnectAsync(settings, token).ConfigureAwait(false);

            try
            {
                IReadOnlyList<RespNodeDetectionFacts> nodes = string.IsNullOrWhiteSpace(connection.ServiceName)
                    ? await ReadAllFactsAsync(connection, token).ConfigureAwait(false)
                    : [];

                var detection = RespTopologyDetector.Detect(new RespTopologyDetectionFacts
                {
                    ConfiguredEndpointCount = connection.ConfiguredEndpoints.Count,
                    ServiceName = connection.ServiceName,
                    TopologySetting = settings.Topology,
                    Nodes = nodes
                });

                return new RespTopologyAdminCreation(CreateAdmin(connection, detection.Kind, nodes), detection,
                    connection.ConfiguredEndpoints);
            }
            catch
            {
                connection.Dispose();

                throw;
            }
        }

        private static Task<RespNodeDetectionFacts[]> ReadAllFactsAsync(RespAdminConnection connection,
            CancellationToken token)
        {
            return Task.WhenAll(connection.ConfiguredEndpoints
                .Select(endpoint => ReadFactsAsync(connection, endpoint, token)));
        }

        private static IRespTopologyAdmin CreateAdmin(RespAdminConnection connection,
            RespOrchestratorTopologyKind kind, IReadOnlyList<RespNodeDetectionFacts> nodes)
        {
            var garnetCluster = kind == RespOrchestratorTopologyKind.GarnetCluster
                                || (kind == RespOrchestratorTopologyKind.Unknown
                                    && nodes.Any(node =>
                                        RespTopologyDetector.Classify(node) == RespNodeFlavour.GarnetCluster));

            return garnetCluster
                ? new GarnetClusterTopologyAdmin(connection, kind)
                : new RedisReplicationTopologyAdmin(connection, kind);
        }

        private static async Task<RespNodeDetectionFacts> ReadFactsAsync(RespAdminConnection connection,
            RespNodeEndpoint endpoint, CancellationToken token)
        {
            var server = await ReadAsync(connection, endpoint, "INFO", "server", token).ConfigureAwait(false);

            if (!ServerInfoParser.TryParse(server, out var parsed))
            {
                return new RespNodeDetectionFacts();
            }

            var cluster = await ReadAsync(connection, endpoint, "CLUSTER", "INFO", token).ConfigureAwait(false);
            var clusterInfoAnswered = cluster?.Contains("cluster_", StringComparison.Ordinal) == true;
            var nodes = clusterInfoAnswered
                ? await ReadAsync(connection, endpoint, "CLUSTER", "NODES", token).ConfigureAwait(false)
                : null;

            return new RespNodeDetectionFacts
            {
                Server = parsed,
                ClusterInfoAnswered = clusterInfoAnswered,
                ExternalManagerIndicated =
                    await connection.HasExternalManagerAsync(endpoint, token).ConfigureAwait(false),
                KnownNodes = ClusterNodesParser.Parse(nodes)
            };
        }

        private static async Task<string> ReadAsync(RespAdminConnection connection, RespNodeEndpoint endpoint,
            string command, string argument, CancellationToken token)
        {
            try
            {
                var reply = await connection.ProbeAsync(endpoint, command, [argument], token).ConfigureAwait(false);

                return reply.ToString();
            }
            catch (RespNodeCommandException)
            {
                return null;
            }
        }
    }
}
