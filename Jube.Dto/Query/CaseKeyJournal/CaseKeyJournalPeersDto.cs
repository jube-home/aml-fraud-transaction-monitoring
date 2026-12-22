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

namespace Jube.Dto.Query.CaseKeyJournal
{
    [Description("How the case key compares with the other case keys of the workflow (its peers), field by field. " +
                 "Only available once the jobs server has built the peer distributions.")]
    [MessagePackObject]
    public class CaseKeyJournalPeersDto
    {
        [Description("True when at least one field could be compared with its peers.")]
        [Key(0)]
        public bool Available { get; set; }

        [Description("Why peers are not available: NotComputed when no peer distributions have been built for the " +
                     "workflow, NoMeasures when none of the key's fields has one.")]
        [Key(1)]
        public string? Reason { get; set; }

        [Description("When the newest of the distributions used was built (UTC).")]
        [Key(2)]
        public DateTimeOffset? ComputedDate { get; set; }

        [Description("How many days of transactions the distributions were built from.")]
        [Key(3)]
        public int? WindowDays { get; set; }

        [Description("Name of the Case Workflow XPath that splits the peers into segments, when the workflow has one.")]
        [Key(4)]
        public string? Segment { get; set; }

        [Description("The key's value of the segment field, whose peers it was compared with.")]
        [Key(5)]
        public string? SegmentValue { get; set; }

        [Description("True when there were no peers in the key's segment and all keys of the workflow were used.")]
        [Key(6)]
        public bool SegmentFallback { get; set; }

        [Description("One comparison for each field, the most unusual first.")]
        [Key(7)]
        public IReadOnlyList<CaseKeyJournalPeerComparison> Comparisons { get; set; } = [];
    }
}