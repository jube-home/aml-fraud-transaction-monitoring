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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Service.Repository.AdvancedAnalyticsTrainingData.Models
{
    public sealed class AdvancedAnalyticsArchiveDescriptionDto
    {
        [Description("Number of rows the model holds in the Archive.")]
        public long Rows { get; init; }

        [Description("Archive rows carrying each of the model's tags; any of them can be the class.")]
        public IReadOnlyDictionary<string, long> TagRows { get; init; } = new Dictionary<string, long>();

        [Description("Numeric columns available as predictors, payload fields apart.")]
        public IReadOnlyList<string> Predictors { get; init; } = [];
    }
}
