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
using Jube.Dto.Repository.CaseResearch;
using Jube.Dto.Query.CaseSearch;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.CaseSummary
{
    [Description("Everything needed to decide whether to open a case, without opening it or taking its lock: " +
                 "the case as the triage list shows it, why it is ranked where it is, how its risk has moved, where " +
                 "it has been, what happened to it and what changed since the caller last looked.")]
    [MessagePackObject]
    public class CaseSummaryDto
    {
        [Description("The case as the triage list shows it.")]
        [Key(0)]
        public CaseSearchRowDto Case { get; set; } = new();

        [Description("Every piece of evidence behind the likelihood, strongest first; empty when none exists yet.")]
        [Key(1)]
        public List<CaseSummaryContributionDto> Contributions { get; set; } = [];

        [Description("The base rate the evidence moved the likelihood away from.")]
        [Key(2)]
        public double? BaseRate { get; set; }

        [Description("The components of the impact band.")]
        [Key(3)]
        public CaseSummaryImpactComponentsDto? Impact { get; set; }

        [Description("The most recent assessments, newest first.")]
        [Key(4)]
        public List<CaseSummaryRiskHistoryItemDto> RiskHistory { get; set; } = [];

        [Description("Every stay in a status, oldest first, with the time spent.")]
        [Key(5)]
        public List<CaseSummaryStayDto> Stays { get; set; } = [];

        [Description("The most recent audit events, newest first.")]
        [Key(6)]
        public List<CaseSummaryEventSummaryDto> RecentEvents { get; set; } = [];

        [Description("The most recent notes, newest first.")]
        [Key(7)]
        public List<CaseSummaryNoteSummaryDto> Notes { get; set; } = [];

        [Description("The most recent research captured on the case, newest first, each with its topic, findings " +
                     "and sources. Research is a record of its own, separate from notes.")]
        [Key(8)]
        public List<CaseResearchDto> Research { get; set; } = [];

        [Description("What happened to earlier cases on the same key.")]
        [Key(9)]
        public CaseSummaryKeyHistoryDto KeyHistory { get; set; } = new();

        [Description("Where the checklist of the status the case is in stands.")]
        [Key(10)]
        public CaseSummaryChecklistSummaryDto Checklist { get; set; } = new();

        [Description("What changed since the caller last looked.")]
        [Key(11)]
        public CaseSummaryDeltaDto Since { get; set; } = new();

        [Description("The Narrative of the case, or null when it has none: the version an analyst approved and " +
                     "fixed when there is one, otherwise the latest version.")]
        [Key(12)]
        public CaseSummaryNarrativeSummaryDto? Narrative { get; set; }
    }
}