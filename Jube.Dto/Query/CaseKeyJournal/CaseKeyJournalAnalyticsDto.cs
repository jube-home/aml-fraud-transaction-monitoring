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
        [Key(0)]
        public JournalAnalyticsMetaDto Meta { get; set; } = new();
        [Key(1)]
        public List<JournalAnalyticsFieldDto> Fields { get; set; } = [];
        [Key(2)]
        public JournalSummary? Summary { get; set; }
        [Key(3)]
        public NotableReport? Notable { get; set; }
        [Key(4)]
        public ProgressionReport? Progression { get; set; }
        [Key(5)]
        public IReadOnlyList<DistributionReport>? Distributions { get; set; }
        [Key(6)]
        public VelocityReport? Velocity { get; set; }
        [Key(7)]
        public GapReport? Gaps { get; set; }
        [Key(8)]
        public NoveltyReport? Novelty { get; set; }
        [Key(9)]
        public IReadOnlyList<CounterpartyProfile>? Counterparties { get; set; }
        [Key(10)]
        public CorrelationReport? Correlation { get; set; }
        [Key(11)]
        public DriftReport? Drift { get; set; }
        [Key(12)]
        public JournalPeersDto? Peers { get; set; }
    }
}
