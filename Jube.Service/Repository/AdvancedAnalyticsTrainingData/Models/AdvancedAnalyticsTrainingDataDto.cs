/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
    public sealed class AdvancedAnalyticsTrainingDataDto
    {
        [Description("Guid that identifies the prepared training data in the cache; pass it to the training " +
                     "tools.")]
        public Guid CachePointer { get; init; }

        [Description("Number of rows in the prepared training data.")]
        public int Rows { get; init; }

        [Description("Number of columns in the prepared training data, the label column included as the last.")]
        public int Columns { get; init; }

        [Description("Zero-based index of the label column, which is always the last column.")]
        public int LabelColumn { get; init; }

        [Description("Names of the predictor columns, in the order the model receives them.")]
        public IReadOnlyList<string> VariableNames { get; init; } = [];

        [Description("Name of the column that held the outcome, 0 or 1 in every row.")]
        public string LabelColumnName { get; init; } = string.Empty;

        [Description("Size of the prepared training data in the cache, in bytes.")]
        public long SizeBytes { get; init; }

        [Description("UTC time after which the cached training data is dropped and must be prepared again.")]
        public DateTime ExpiryDate { get; init; }

        [Description("Number of blank cells in the source table, which the missing value policy handled.")]
        public int MissingValues { get; init; }

        [Description("Number of rows whose label is 1.")]
        public int PositiveLabels { get; init; }
    }
}