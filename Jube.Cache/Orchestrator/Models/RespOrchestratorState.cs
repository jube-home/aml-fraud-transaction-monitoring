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
using Jube.Data.Repository.Models;
using Newtonsoft.Json;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Cache.Orchestrator.Models
{
    public sealed record RespOrchestratorState
    {
        [JsonProperty("schema")]
        public int Schema { get; init; } = 1;

        [JsonProperty("topologyKindId")]
        public RespOrchestratorTopologyKind TopologyKindId { get; init; }

        [JsonProperty("formed")]
        public bool Formed { get; init; }

        [JsonProperty("primaryNodeKey")]
        public string PrimaryNodeKey { get; init; }

        [JsonProperty("primaryEndpoint")]
        public string PrimaryEndpoint { get; init; }

        [JsonProperty("primaryGeneration")]
        public long PrimaryGeneration { get; init; }

        [JsonProperty("lastFailoverUtc")]
        public DateTime? LastFailoverUtc { get; init; }

        [JsonProperty("failoverCount")]
        public int FailoverCount { get; init; }

        [JsonProperty("intent")]
        public RespFailoverIntent Intent { get; init; }

        [JsonProperty("roster")]
        public IReadOnlyDictionary<string, DateTime> Roster { get; init; } = new Dictionary<string, DateTime>();

        [JsonProperty("updatedByInstance")]
        public string UpdatedByInstance { get; init; }

        [JsonProperty("abandonedTargetNodeKey")]
        public string AbandonedTargetNodeKey { get; init; }

        [JsonProperty("abandonedTargetEndpoint")]
        public string AbandonedTargetEndpoint { get; init; }

        [JsonProperty("abandonedUtc")]
        public DateTime? AbandonedUtc { get; init; }

        [JsonIgnore]
        public string AbandonedEntry => AbandonedTargetNodeKey == null
            ? null
            : string.Create(CultureInfo.InvariantCulture, $"{AbandonedTargetNodeKey}|{AbandonedUtc?.Ticks}");

        [JsonIgnore]
        public string LastFailoverEntry => LastFailoverUtc == null
            ? null
            : string.Create(CultureInfo.InvariantCulture, $"{FailoverCount}|{LastFailoverUtc.Value.Ticks}");

        public RespOrchestratorState WithAbandonedTarget(string nodeKey, string endpoint, DateTime abandonedUtc)
        {
            return this with
            {
                Intent = null,
                AbandonedTargetNodeKey = nodeKey,
                AbandonedTargetEndpoint = endpoint,
                AbandonedUtc = abandonedUtc
            };
        }

        public RespOrchestratorState WithoutAbandonedTarget()
        {
            return this with { AbandonedTargetNodeKey = null, AbandonedTargetEndpoint = null, AbandonedUtc = null };
        }
    }
}
