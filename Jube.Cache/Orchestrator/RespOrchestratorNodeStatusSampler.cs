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
    public static class RespOrchestratorNodeStatusSampler
    {
        public static IReadOnlyList<RespNodeStatusSample> Sample(RespTopologyObservation observation,
            RespOrchestratorState state, long? term, RespOrchestratorSettings settings, DateTime utcNow)
        {
            var primary = RespOrchestratorQuorumEvaluator.PrimaryNode(observation, state);

            return
            [
                .. observation.Nodes.Select(node => new RespNodeStatusSample
                {
                    CreatedDate = utcNow,
                    Instance = settings.InstanceName,
                    ClusterName = settings.ClusterName,
                    Term = term,
                    NodeEndpoint = node.Endpoint?.ToString(),
                    NodeKey = node.NodeKey,
                    RoleId = Role(node, primary),
                    Reachable = node.Reachable,
                    Generation = node.Generation,
                    ReplicationOffset = node.ReplicationOffset,
                    LagBytes = Lag(node, primary),
                    PrimaryLinkUp = node.PrimaryLinkUp
                })
            ];
        }

        private static RespOrchestratorNodeRole Role(RespNodeObservation node, RespNodeObservation primary)
        {
            if (!node.Reachable)
            {
                return RespOrchestratorNodeRole.Unreachable;
            }

            if (node.IsPrimary)
            {
                return node.OwnsData || node.NodeKey == primary?.NodeKey
                    ? RespOrchestratorNodeRole.Primary
                    : RespOrchestratorNodeRole.Unassigned;
            }

            return node.PrimaryNodeKey == null
                ? RespOrchestratorNodeRole.Unassigned
                : RespOrchestratorNodeRole.Replica;
        }

        private static long? Lag(RespNodeObservation node, RespNodeObservation primary)
        {
            return node is { Reachable: true, IsPrimary: false, ReplicationOffset: { } offset }
                   && primary?.ReplicationOffset is { } head
                   && node.PrimaryNodeKey == primary.NodeKey
                ? Math.Max(0, head - offset)
                : null;
        }
    }
}
