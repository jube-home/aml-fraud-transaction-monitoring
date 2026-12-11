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

using System;

namespace Jube.Data.Query.GetModelGovernanceSubjectQuery
{
    public class GetModelGovernanceSubjectQueryDto
    {
        public int? EntityAnalysisModelId { get; set; }
        public Guid? EntityAnalysisModelGuid { get; set; }
        public string Name { get; set; }
        public int EntityId { get; set; }
        public string ScoreName { get; set; }
        public double? Score { get; set; }
        public int? Models { get; set; }
        public DateTime? CompletedDate { get; set; }
        public int ApprovalKindId { get; set; }
        public int ApprovalEntityId { get; set; }
        public int? Version { get; set; }
        public string MetricsJson { get; set; }
        public string CalibratorJson { get; set; }
    }
}
