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

namespace Jube.Service.Repository.AdvancedAnalyticsTrainingData.Models
{
    public sealed class AdvancedAnalyticsTrainingDataPreparedDto
    {
        public Guid CachePointer { get; init; }
        public int Rows { get; init; }
        public int LabelColumn { get; init; }
        public IReadOnlyList<string> VariableNames { get; init; } = [];
        public IReadOnlyList<int> ProcessingTypeIds { get; init; } = [];
        public int PositiveLabels { get; init; }
        public int TrainRows { get; init; }
        public int ValidationRows { get; init; }
        public int TestRows { get; init; }
        public int SyntheticRows { get; init; }
        public double? PopulationRate { get; init; }
        public IReadOnlyList<string> Cautions { get; init; } = [];
        public DateTime ExpiryDate { get; init; }
    }
}
