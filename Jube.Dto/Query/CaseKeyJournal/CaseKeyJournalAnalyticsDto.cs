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
    [Description("Statistics computed by the endpoint over the history of a case key. Only the sections asked " +
                 "for are present.")]
    [MessagePackObject]
    public class CaseKeyJournalAnalyticsDto
    {
        [Description("What was analysed, including whether there are too few transactions for the statistics to " +
                     "be relied on.")]
        [Key(0)]
        public CaseKeyJournalAnalyticsMetaDto Meta { get; set; } = new();

        [Description("The fields the analytics worked with.")]
        [Key(1)]
        public List<CaseKeyJournalAnalyticsFieldDto> Fields { get; set; } = [];

        [Description("Number of events, first and last time, active days, activations, peak elevation and a " +
                     "summary of each field; null unless that section was asked for.")]
        [Key(2)]
        public CaseKeyJournalSummary? Summary { get; set; }

        [Description("Per-field norms, the events that depart from them and the fields too thin to judge; null " +
                     "unless that section was asked for.")]
        [Key(3)]
        public CaseKeyJournalNotableReport? Notable { get; set; }

        [Description("The values of each field bucketed over time; null unless that section was asked for.")]
        [Key(4)]
        public CaseKeyJournalProgressionReport? Progression { get; set; }

        [Description("Per field: count, minimum, maximum, mean, median, 5th and 95th percentile, histogram " +
                     "bins, box summary and where the latest value sits; null unless that section was asked " +
                     "for.")]
        [Key(5)]
        public IReadOnlyList<CaseKeyJournalDistributionReport>? Distributions { get; set; }

        [Description("Events by hour of day and weekday, and the bursts of activity; null unless that section " +
                     "was asked for.")]
        [Key(6)]
        public CaseKeyJournalVelocityReport? Velocity { get; set; }

        [Description("Histogram of the time between events, the median gap in hours and the longest dormant " +
                     "spell; null unless that section was asked for.")]
        [Key(7)]
        public CaseKeyJournalGapReport? Gaps { get; set; }

        [Description("Fields and values appearing for the first time, with the events they appear in; null " +
                     "unless that section was asked for.")]
        [Key(8)]
        public CaseKeyJournalNoveltyReport? Novelty { get; set; }

        [Description("Per counterparty field: distinct values, concentration, how many are new and the most " +
                     "frequent; null unless that section was asked for.")]
        [Key(9)]
        public IReadOnlyList<CaseKeyJournalCounterpartyProfile>? Counterparties { get; set; }

        [Description("Correlation matrix between the numeric fields and the strongest pairs; null unless that " +
                     "section was asked for.")]
        [Key(10)]
        public CaseKeyJournalCorrelationReport? Correlation { get; set; }

        [Description("Recent events compared with prior events either side of a split time, field by field; " +
                     "null unless that section was asked for.")]
        [Key(11)]
        public CaseKeyJournalDriftReport? Drift { get; set; }

        [Description("How the case key compares with the other case keys of the workflow, field by field; null " +
                     "unless that section was asked for or the peer distributions are not yet built.")]
        [Key(12)]
        public CaseKeyJournalPeersDto? Peers { get; set; }
    }
}