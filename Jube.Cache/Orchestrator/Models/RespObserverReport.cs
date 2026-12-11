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
using Newtonsoft.Json;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Cache.Orchestrator.Models
{
    public sealed record RespObserverReport
    {
        [JsonProperty("primaryNodeKey")]
        public string PrimaryNodeKey { get; init; }

        [JsonProperty("primaryReachable")]
        public bool PrimaryReachable { get; init; }

        [JsonProperty("evidenceId")]
        public RespOrchestratorEvidence? EvidenceId { get; init; }

        [JsonProperty("unreachableSinceUtc")]
        public DateTime? UnreachableSinceUtc { get; init; }

        [JsonProperty("replicaLinksDown")]
        public int ReplicaLinksDown { get; init; }

        [JsonProperty("replicasReachable")]
        public int ReplicasReachable { get; init; }

        [JsonProperty("reachableEndpoints")]
        public IReadOnlyList<string> ReachableEndpoints { get; init; } = [];

        [JsonProperty("followedNodeKey")]
        public string FollowedNodeKey { get; init; }

        [JsonProperty("followedReachable")]
        public bool FollowedReachable { get; init; }

        [JsonProperty("followedEvidenceId")]
        public RespOrchestratorEvidence? FollowedEvidenceId { get; init; }

        [JsonProperty("reportedUtc")]
        public DateTime ReportedUtc { get; init; }
    }
}
