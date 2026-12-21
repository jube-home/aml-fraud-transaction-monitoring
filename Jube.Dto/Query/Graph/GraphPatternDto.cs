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
    public class GraphPatternDto
    {
        [Description("Identifier of the pattern instance. Server-assigned.")]
        [Key(0)]
        public long Id { get; set; }

        [Description(
            "The kind of pattern: 1 FanOut, 2 FanIn, 3 GatherScatter, 4 ScatterGather, 5 TemporalCycle, 6 PassThrough, " +
            "7 SmurfTypeOne, 8 SmurfTypeTwo, 9 StructuringWindow, 10 DenseBlock.")]
        [Key(1)]
        public int KindId { get; set; }

        [Description("The name of the kind, as listed for KindId. Null when the kind is not known.")]
        [Key(2)]
        public string? Kind { get; set; }

        [Description("The node the instance is anchored on. Null when the caller may not see it.")]
        [Key(3)]
        public GraphNodeDto? Anchor { get; set; }

        [Description("The detector's score; its meaning depends on the kind and is stated in Parameters.")]
        [Key(4)]
        public double Score { get; set; }

        [Description("Start of the period the instance covers (UTC).")]
        [Key(5)]
        public DateTimeOffset WindowFrom { get; set; }

        [Description("End of the period the instance covers (UTC).")]
        [Key(6)]
        public DateTimeOffset WindowTo { get; set; }

        [Description("The detector's parameters and measured values, by name.")]
        [Key(7)]
        public Dictionary<string, double> Parameters { get; set; } = [];

        [Description("Archive identifiers of the transactions that form the instance.")]
        [Key(8)]
        public List<long> ArchiveIds { get; set; } = [];

        [Description("Number of nodes in the instance.")]
        [Key(9)]
        public int MemberCount { get; set; }

        [Description("The nodes of the instance the caller may see, with the part each plays.")]
        [Key(10)]
        public List<GraphPatternMemberDto> Members { get; set; } = [];

        [Description("Where the instance stands: 1 New, 2 Seen, 3 Dismissed, 4 Cased.")]
        [Key(11)]
        public int StateId { get; set; }

        [Description("Identifier of the case opened from the pattern. Null when none was.")]
        [Key(12)]
        public int? CaseId { get; set; }

        [Description("When a detector first found the instance (UTC).")]
        [Key(13)]
        public DateTimeOffset FirstDetectedDate { get; set; }

        [Description("When a detector last found the instance (UTC).")]
        [Key(14)]
        public DateTimeOffset LastDetectedDate { get; set; }

        [Description("The user who last marked the instance seen, dismissed or cased. Null while it is new.")]
        [Key(15)]
        public string? DecidedUser { get; set; }

        [Description("When that decision was made (UTC). Null while it is new.")]
        [Key(16)]
        public DateTimeOffset? DecidedDate { get; set; }

        [Description("A one-line reading of the instance in the caller's language.")]
        [Key(17)]
        public string? Sentence { get; set; }
    }
}