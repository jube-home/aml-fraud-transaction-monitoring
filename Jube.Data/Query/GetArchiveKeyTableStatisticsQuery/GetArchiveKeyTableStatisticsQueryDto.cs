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

namespace Jube.Data.Query.GetArchiveKeyTableStatisticsQuery
{
    using System;

    public class GetArchiveKeyTableStatisticsQueryDto
    {
        public string TableName { get; set; }
        public double EstimatedRows { get; set; }
        public long TableSizeBytes { get; set; }
        public long TotalSizeBytes { get; set; }
        public long LiveTuples { get; set; }
        public long DeadTuples { get; set; }
        public long ModificationsSinceAnalyse { get; set; }
        public DateTime? LastVacuumDate { get; set; }
        public DateTime? LastAnalyseDate { get; set; }
    }
}
