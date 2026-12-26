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

using Jube.Cache.Orchestrator.Models;
using Jube.Data.Repository.Models;

namespace Jube.Cache.Orchestrator
{
    public static class RespTopologyDetector
    {
        public static RespTopologyDetection Detect(RespTopologyDetectionFacts facts)
        {
            var nodes = facts?.Nodes?.Where(node => node != null).ToList() ?? [];
            var flavours = nodes.Select(Classify)
                .Where(flavour => flavour != RespNodeFlavour.Unrecognised)
                .Distinct()
                .ToList();

            if (!string.IsNullOrWhiteSpace(facts?.ServiceName)
                || nodes.Any(node => node.ExternalManagerIndicated)
                || flavours.Contains(RespNodeFlavour.Sentinel))
            {
                return new RespTopologyDetection(RespOrchestratorTopologyKind.SentinelManaged,
                    RespOrchestratorMode.Refused, RespTopologyConcern.ExternalManager);
            }

            if (IsSetting(facts, RespOrchestratorTopologyKind.GarnetCluster))
            {
                return GarnetCluster(nodes);
            }

            if (IsSetting(facts, RespOrchestratorTopologyKind.RedisReplication))
            {
                return RedisReplication();
            }

            return flavours.Count switch
            {
                0 => Idle(RespOrchestratorTopologyKind.Unknown, RespTopologyConcern.NoRecognisedNode),
                1 => ForFlavour(flavours[0], facts?.ConfiguredEndpointCount ?? 0, nodes),
                _ => Idle(RespOrchestratorTopologyKind.Unknown, RespTopologyConcern.MixedFlavours)
            };
        }

        public static RespNodeFlavour Classify(RespNodeDetectionFacts node)
        {
            var server = node?.Server;

            if (server == null)
            {
                return RespNodeFlavour.Unrecognised;
            }

            if (IsMode(server, "sentinel"))
            {
                return RespNodeFlavour.Sentinel;
            }

            if (!string.IsNullOrEmpty(server.GarnetVersion))
            {
                if (node.ClusterInfoAnswered)
                {
                    return RespNodeFlavour.GarnetCluster;
                }

                return IsMode(server, "cluster")
                    ? RespNodeFlavour.Unrecognised
                    : RespNodeFlavour.GarnetStandalone;
            }

            if (string.IsNullOrEmpty(server.RedisVersion))
            {
                return RespNodeFlavour.Unrecognised;
            }

            if (IsMode(server, "cluster"))
            {
                return RespNodeFlavour.RedisCluster;
            }

            return IsMode(server, "standalone")
                ? RespNodeFlavour.RedisStandalone
                : RespNodeFlavour.Unrecognised;
        }

        private static RespTopologyDetection ForFlavour(RespNodeFlavour flavour, int configuredEndpointCount,
            IReadOnlyList<RespNodeDetectionFacts> nodes)
        {
            return flavour switch
            {
                RespNodeFlavour.RedisCluster => new RespTopologyDetection(RespOrchestratorTopologyKind.RedisCluster,
                    RespOrchestratorMode.ObserveOnly, RespTopologyConcern.None),
                RespNodeFlavour.GarnetCluster => GarnetCluster(nodes),
                RespNodeFlavour.RedisStandalone when configuredEndpointCount > 1 => RedisReplication(),
                RespNodeFlavour.GarnetStandalone => Idle(RespOrchestratorTopologyKind.GarnetStandalone,
                    configuredEndpointCount > 1
                        ? RespTopologyConcern.NodesCannotReplicate
                        : RespTopologyConcern.None),
                _ => Idle(RespOrchestratorTopologyKind.SingleNode, RespTopologyConcern.None)
            };
        }

        private static RespTopologyDetection GarnetCluster(IReadOnlyList<RespNodeDetectionFacts> nodes)
        {
            var multipleShards = nodes.Any(node =>
                node.KnownNodes?.Count(known => known is { IsPrimary: true, OwnsData: true }) > 1);

            return multipleShards
                ? Idle(RespOrchestratorTopologyKind.Unknown, RespTopologyConcern.MultipleShards)
                : new RespTopologyDetection(RespOrchestratorTopologyKind.GarnetCluster, RespOrchestratorMode.Act,
                    RespTopologyConcern.None);
        }

        private static RespTopologyDetection RedisReplication()
        {
            return new RespTopologyDetection(RespOrchestratorTopologyKind.RedisReplication,
                RespOrchestratorMode.ObserveOnly, RespTopologyConcern.None);
        }

        private static RespTopologyDetection Idle(RespOrchestratorTopologyKind kind, RespTopologyConcern concern)
        {
            return new RespTopologyDetection(kind, RespOrchestratorMode.Idle, concern);
        }

        private static bool IsSetting(RespTopologyDetectionFacts facts, RespOrchestratorTopologyKind kind)
        {
            return string.Equals(facts?.TopologySetting?.Trim(), kind.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsMode(RespServerInfo server, string mode)
        {
            return string.Equals(server.RedisMode, mode, StringComparison.OrdinalIgnoreCase);
        }
    }
}