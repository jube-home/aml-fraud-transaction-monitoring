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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.Graph
{
    [MessagePackObject]
    public class GraphCommunityDto
    {
        [Description("Identifier of the community. Server-assigned.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("Number of nodes in the community.")]
        [Key(1)]
        public int Size { get; set; }

        [Description("Edges inside the community divided by the edges possible between its members, from 0 to 1.")]
        [Key(2)]
        public double Density { get; set; }

        [Description("Members whose case key closed as Confirmed.")]
        [Key(3)]
        public int ConfirmedCount { get; set; }

        [Description("Members whose case key closed with any outcome.")]
        [Key(4)]
        public int ClosedCount { get; set; }

        [Description("ConfirmedCount over ClosedCount, from 0 to 1. Null when no member has a closed case.")]
        [Key(5)]
        public double? ConfirmedRate { get; set; }

        [Description(
            "ConfirmedRate over the tenant-wide confirmed rate; above 1 means riskier than typical. Null when either rate is unknown.")]
        [Key(6)]
        public double? TenantRateRatio { get; set; }

        [Description("The dominant node types of the community, for display.")]
        [Key(7)]
        public string? Label { get; set; }

        [Description("When the community detection that produced the community ran (UTC).")]
        [Key(8)]
        public DateTimeOffset ComputedDate { get; set; }

        [Description(
            "The most central members by PageRank, at most 50, when one community is read. Empty in a list of communities.")]
        [Key(9)]
        public List<GraphNodeDto> Members { get; set; } = [];

        [Description("A one-line reading of the community in the caller's language.")]
        [Key(10)]
        public string? Sentence { get; set; }
    }
}