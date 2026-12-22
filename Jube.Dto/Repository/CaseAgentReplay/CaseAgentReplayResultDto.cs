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

namespace Jube.Dto.Repository.CaseAgentReplay
{
    [Description(
        "One closed case of a replay: what people decided, what the model recommended and why, and what an auditor made of it.")]
    [MessagePackObject]
    public class CaseAgentReplayResultDto
    {
        [Description("The result's identifier.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("The closed case.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Description("The Case Workflow of the case.")]
        [Key(2)]
        public string? CaseWorkflowName { get; set; }

        [Description("The key name of the case.")]
        [Key(3)]
        public string? CaseKey { get; set; }

        [Description("The key value of the case.")]
        [Key(4)]
        public string? CaseKeyValue { get; set; }

        [Description("The outcome people reached: 1 Confirmed, 2 Not confirmed.")]
        [Key(5)]
        public int HumanOutcomeId { get; set; }

        [Description(
            "The outcome the model recommended: 1 Confirmed, 2 Not confirmed, 0 inconclusive; empty when the answer was unusable.")]
        [Key(6)]
        public int? RecommendedOutcomeId { get; set; }

        [Description(
            "1 Agreed, 2 Missed risk (people confirmed, the model did not), 3 Over-escalated (the model confirmed, people did not), 4 Inconclusive (people did not confirm, the model could not say), 5 Unusable.")]
        [Key(7)]
        public int VerdictId { get; set; }

        [Description("The cut-off of the facts shown to the model, in UTC.")]
        [Key(8)]
        public DateTime AsOfDate { get; set; }

        [Description(
            "What the model wrote to explain itself; empty when the answer was unusable or the replay ran before reasons were kept.")]
        [Key(9)]
        public string? Rationale { get; set; }

        [Description("The facts the model said it relied on.")]
        [Key(10)]
        public List<string> Evidence { get; set; } = [];

        [Description(
            "The auditor's finding: 1 The agent was right, 2 The analyst was right, 3 Unclear; empty until audited.")]
        [Key(11)]
        public int? DispositionId { get; set; }

        [Description("Who last set the disposition.")]
        [Key(12)]
        public string? DispositionUser { get; set; }

        [Description("When the disposition was last set, in UTC.")]
        [Key(13)]
        public DateTime? DispositionDate { get; set; }

        [Description("How many audit notes the result carries.")]
        [Key(14)]
        public int Notes { get; set; }

        [Description("When the case was created, in UTC.")]
        [Key(15)]
        public DateTime? CaseCreatedDate { get; set; }

        [Description("When the case was closed, in UTC.")]
        [Key(16)]
        public DateTime? ClosedDate { get; set; }

        [Description("The analyst who closed the case.")]
        [Key(17)]
        public string? ClosedUser { get; set; }
    }
}