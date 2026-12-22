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
    public sealed class AdvancedAnalyticsTrainingDataArchiveDto
    {
        [Description("Guid of the prepared training data in the cache; pass it to the training tools.")]
        public Guid CachePointer { get; init; }

        [Description("Number of rows sampled.")]
        public int Rows { get; init; }

        [Description("Zero-based index of the label column, always the last.")]
        public int LabelColumn { get; init; }

        [Description("Predictor names, in order; pass them as variableNames.")]
        public IReadOnlyList<string> VariableNames { get; init; } = [];

        [Description("Processing type of each predictor, in the same order; pass them as processingTypeIds.")]
        public IReadOnlyList<int> ProcessingTypeIds { get; init; } = [];

        [Description("Rows whose class is 1.")]
        public int PositiveLabels { get; init; }

        [Description("Where the class came from: Tags or Anomaly.")]
        public string ClassSource { get; init; } = string.Empty;

        [Description("What must be told to the person alongside any result.")]
        public IReadOnlyList<string> Cautions { get; init; } = [];

        [Description("UTC time after which the cached data must be prepared again.")]
        public DateTime ExpiryDate { get; init; }
    }
}
