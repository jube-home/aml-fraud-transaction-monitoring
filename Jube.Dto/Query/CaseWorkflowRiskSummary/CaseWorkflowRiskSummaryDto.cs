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

namespace Jube.Dto.Query.CaseWorkflowRiskSummary
{
    [Description("What case risk of one Case Workflow can learn from and the ranking settings in force.")]
    [MessagePackObject]
    public class CaseWorkflowRiskSummaryDto
    {
        [Description("Guid of the Case Workflow.")]
        [Key(0)]
        public Guid CaseWorkflowGuid { get; set; }

        [Description(
            "What the statuses of the workflow are missing for case risk to learn: 0 nothing, 1 no status records any outcome, 2 no status records a confirmed outcome, 3 no status records a not confirmed outcome.")]
        [Key(1)]
        public int LearningGapId { get; set; }

        [Description("Each ranking setting with the value in force.")]
        [Key(2)]
        public List<CaseWorkflowRiskSummarySettingDto> Settings { get; set; } = [];
    }
}