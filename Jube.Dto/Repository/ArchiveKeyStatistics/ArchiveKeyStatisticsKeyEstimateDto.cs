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

namespace Jube.Dto.Repository.ArchiveKeyStatistics
{
    [Description("The estimated rows of one key name across every tenant.")]
    [MessagePackObject]
    public class ArchiveKeyStatisticsKeyEstimateDto
    {
        [Description("The key name.")]
        [Key(0)]
        public string Key { get; set; } = string.Empty;

        [Description("The share of the Archive Keys table the name makes up, from 0 to 1.")]
        [Key(1)]
        public double Frequency { get; set; }

        [Description("The estimated number of rows: the share times the estimated rows of the table.")]
        [Key(2)]
        public double EstimatedRows { get; set; }
    }
}