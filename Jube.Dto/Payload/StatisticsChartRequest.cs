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

namespace Jube.Dto.Payload
{
    [MessagePackObject]
    public sealed record StatisticsChartRequest(
        [property: Key(0)]
        [property: Description("Title drawn above the chart.")]
        string Title,
        [property: Key(1)]
        [property: Description("Unit of the values, for the axis. None when omitted.")]
        string? Unit,
        [property: Key(2)]
        [property: Description("True to draw for a dark theme.")]
        bool Dark,
        [property: Key(3)]
        [property: Description("Colour of the bars or box as a CSS colour. The default colour when omitted.")]
        string? Colour,
        [property: Key(4)]
        [property: Description("The column statistics to draw.")]
        ColumnStatistics Statistics,
        [property: Key(5)]
        [property:
            Description("The grid area the statistics were read from; the caller must be allowed to read that grid.")]
        string Area);
}