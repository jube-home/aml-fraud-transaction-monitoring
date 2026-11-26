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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Data.Query.GetCaseAgentReplayResultsQuery
{
    using System;

    public class GetCaseAgentReplayResultsQueryDto
    {
        public long Id { get; set; }
        public int CaseId { get; set; }
        public short HumanOutcomeId { get; set; }
        public short? RecommendedOutcomeId { get; set; }
        public DateTime AsOfDate { get; set; }
        public string Rationale { get; set; }
        public string Evidence { get; set; }
        public short? DispositionId { get; set; }
        public string DispositionUser { get; set; }
        public DateTime? DispositionDate { get; set; }
        public string CaseKey { get; set; }
        public string CaseKeyValue { get; set; }
        public DateTime? CaseCreatedDate { get; set; }
        public DateTime? ClosedDate { get; set; }
        public string ClosedUser { get; set; }
        public string CaseWorkflowName { get; set; }
        public int Notes { get; set; }
    }
}
