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
    public sealed record RespFailoverIntent
    {
        [JsonProperty("kindId")]
        public RespPlannedActionKind KindId { get; init; }

        [JsonProperty("byInstance")]
        public string ByInstance { get; init; }

        [JsonProperty("term")]
        public long? Term { get; init; }

        [JsonProperty("targetNodeKey")]
        public string TargetNodeKey { get; init; }

        [JsonProperty("targetEndpoint")]
        public string TargetEndpoint { get; init; }

        [JsonProperty("fromPrimaryNodeKey")]
        public string FromPrimaryNodeKey { get; init; }

        [JsonProperty("candidateOffset")]
        public long? CandidateOffset { get; init; }

        [JsonProperty("lastPrimaryOffset")]
        public long? LastPrimaryOffset { get; init; }

        [JsonProperty("evidenceId")]
        public RespOrchestratorEvidence? EvidenceId { get; init; }

        [JsonProperty("degradedQuorum")]
        public bool DegradedQuorum { get; init; }

        [JsonProperty("issuedUtc")]
        public DateTime IssuedUtc { get; init; }
    }
}
