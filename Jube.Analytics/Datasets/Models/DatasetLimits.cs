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

namespace Jube.Analytics.Datasets.Models
{
    public sealed record DatasetLimits(
        long MaxBytes = 50L * 1024 * 1024,
        int MaxRows = 1_000_000,
        int MaxColumns = 500,
        int MaxCellLength = 1024,
        int MaxHeaderLength = 128,
        int MaxStoredTextLength = 64,
        int MaxQueuedUploads = 8)
    {
        public static DatasetLimits Default { get; } = new();
    }
}