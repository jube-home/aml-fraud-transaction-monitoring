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

namespace Jube.Dto.Repository.VisualisationRegistryDatasource
{
    [MessagePackObject]
    public class VisualisationRegistryDatasourceKindFitDto
    {
        [Description("The chart kind, from DatasourceDisplayKind.")]
        [Key(0)]
        public int KindId { get; set; }

        [Description(
            "True when the chart can be drawn from these columns by position alone. False means columns have to be assigned to its roles before it can be drawn.")]
        [Key(1)]
        public bool FitsByPosition { get; set; }

        [Description("Why the chart cannot be drawn by position, in plain language. Null when it fits.")]
        [Key(2)]
        public string? Reason { get; set; }
    }
}