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
using MessagePack;
using System;
using System.Collections.Generic;
using Jube.GraphRecallProtocol.Models;
using Newtonsoft.Json;

namespace Jube.GraphRecallProtocol
{
    [MessagePackObject]
    public sealed class GraphEntity
    {
        public const int DefaultBeyond = 5;

        private readonly SortedDictionary<string, GraphTagProximity> tags = new(StringComparer.Ordinal);
        private readonly SortedSet<string> patterns = new(StringComparer.Ordinal);

        [SerializationConstructor]
        public GraphEntity() : this(DefaultBeyond)
        {
        }

        public GraphEntity(int beyond = DefaultBeyond)
        {
            Beyond = beyond;
            DistanceToConfirmed = beyond;
            DistanceToNotConfirmed = beyond;
            NearestTagDistance = beyond;
            RelaxedDistanceToConfirmed = beyond;
        }

        [IgnoreMember]
        [JsonIgnore] public int Beyond { get; }
        [Key(0)]
        [JsonIgnore] public bool ReportTable { get; set; } = true;

        [Key(1)]
        public string Value { get; set; } = string.Empty;
        [Key(2)]
        public bool Known { get; set; }
        [Key(3)]
        public bool Hub { get; set; }
        [Key(4)]
        public int Degree { get; set; }
        [Key(5)]
        public int DegreeMoney { get; set; }
        [Key(6)]
        public int DegreeIdentity { get; set; }
        [Key(7)]
        public int HubNeighbourCount { get; set; }
        [Key(8)]
        public int DistanceToConfirmed { get; set; }
        [Key(9)]
        public int DistanceToNotConfirmed { get; set; }
        [Key(10)]
        public int ConfirmedWithin1 { get; set; }
        [Key(11)]
        public int ConfirmedWithin2 { get; set; }
        [Key(12)]
        public int ConfirmedWithin3 { get; set; }
        [Key(13)]
        public long CommunityId { get; set; }
        [Key(14)]
        public int CommunitySize { get; set; }
        [Key(15)]
        public double CommunityConfirmedRate { get; set; }
        [Key(16)]
        public double CommunityRateRatio { get; set; }
        [Key(17)]
        public double PageRank { get; set; }
        [Key(18)]
        public double HubScore { get; set; }
        [Key(19)]
        public double AuthorityScore { get; set; }
        [Key(20)]
        public double ClusteringCoefficient { get; set; }
        [Key(21)]
        public double PropagationScore { get; set; }
        [Key(22)]
        public int CoreNumber { get; set; }
        [Key(23)]
        public string NearestTag { get; set; } = string.Empty;
        [Key(24)]
        public int NearestTagDistance { get; set; }
        [Key(25)]
        public GraphEdgeFacts Edge { get; set; } = new();
        [Key(26)]
        public bool BridgesCommunities { get; set; }
        [Key(27)]
        public bool BridgesToTagged { get; set; }
        [Key(28)]
        public int RelaxedDistanceToConfirmed { get; set; }
        [Key(29)]
        public IReadOnlyDictionary<string, GraphTagProximity> Tags
        {
            get => tags;
            init
            {
                foreach (var (name, proximity) in value ?? new Dictionary<string, GraphTagProximity>())
                {
                    tags[name] = proximity;
                }
            }
        }

        [Key(30)]
        public IReadOnlyCollection<string> Patterns
        {
            get => patterns;
            init => patterns.UnionWith(value ?? []);
        }

        public void AddTag(string name, GraphTagProximity proximity)
        {
            if (string.IsNullOrEmpty(name) || proximity == null)
            {
                return;
            }

            tags[name] = proximity;

            if (proximity.Distance >= NearestTagDistance)
            {
                return;
            }

            NearestTag = name;
            NearestTagDistance = proximity.Distance;
        }

        public void AddPattern(string kind)
        {
            if (!string.IsNullOrEmpty(kind))
            {
                patterns.Add(kind);
            }
        }

        public GraphTagProximity Tag(string name)
        {
            return name != null && tags.TryGetValue(name, out var proximity)
                ? proximity
                : GraphTagProximity.Unknown(Beyond);
        }

        public bool Pattern(string kind)
        {
            return kind != null && patterns.Contains(kind);
        }
    }
}
