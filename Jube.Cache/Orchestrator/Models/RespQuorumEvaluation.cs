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

using Jube.Data.Repository.Models;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Cache.Orchestrator.Models
{
    public sealed record RespQuorumEvaluation
    {
        public DateTime CreatedDate { get; init; }

        public string Instance { get; init; }

        public string ClusterName { get; init; }

        public bool Enabled { get; init; }

        public RespOrchestratorTopologyKind TopologyKindId { get; init; }

        public RespOrchestratorMode ModeId { get; init; }

        public bool IsLeader { get; init; }

        public string LeaderInstance { get; init; }

        public long? Term { get; init; }

        public bool EtcdReachable { get; init; }

        public int EtcdMembersConfigured { get; init; }

        public int EtcdMembersHealthy { get; init; }

        public bool EtcdQuorumMet { get; init; }

        public int ObserverRoster { get; init; }

        public int ObserversLive { get; init; }

        public int ObserverQuorumRequired { get; init; }

        public RespOrchestratorQuorumBasis ObserverQuorumBasisId { get; init; } = RespOrchestratorQuorumBasis.Roster;

        public bool ObserverQuorumMet { get; init; }

        public int ObserversReportingPrimaryUnreachable { get; init; }

        public string PrimaryEndpoint { get; init; }

        public bool PrimaryReachable { get; init; }

        public RespOrchestratorEvidence? EvidenceId { get; init; }

        public int NodesConfigured { get; init; }

        public int NodesReachable { get; init; }

        public int ReplicasAttached { get; init; }

        public RespOrchestratorRedundancy RedundancyId { get; init; } = RespOrchestratorRedundancy.NoPrimary;

        public long? MaximumReplicaLagBytes { get; init; }

        public string CandidateEndpoint { get; init; }

        public RespOrchestratorQuorumState QuorumStateId { get; init; } = RespOrchestratorQuorumState.Lost;

        public IReadOnlyList<string> RosterInstances { get; init; } = [];

        public IReadOnlyList<string> DepartedInstances { get; init; } = [];

        public bool PrimaryRoleLost { get; init; }

        public bool PromotionInFlight { get; init; }
    }
}
