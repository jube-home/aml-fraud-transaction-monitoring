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
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.VisualisationRegistryDatasource
{
    [MessagePackObject]
    public class VisualisationRegistryDatasourceLayoutTileDto
    {
        [Description("Numeric identifier of the Datasource whose tile is being placed. It must belong to the " +
                     "Visualisation Registry named in the layout.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("The Version of the Datasource the caller last read. A tile changed by someone else since " +
                     "then refuses the whole layout. Returned as the new Version once the layout is saved.")]
        [Key(1)]
        public int Version { get; set; }

        [Description("The 1-based grid column the tile starts in. 0 leaves the tile unplaced so it flows into " +
                     "the first free cell in Priority order.")]
        [Key(2)]
        public int ColumnStart { get; set; }

        [Description("The 1-based grid row the tile starts in. 0 leaves the tile unplaced so it flows into the " +
                     "first free cell in Priority order.")]
        [Key(3)]
        public int RowStart { get; set; }

        [Description("Number of grid columns the tile spans. 0 or more.")]
        [Key(4)]
        public int ColumnSpan { get; set; }

        [Description("Number of grid rows the tile spans. 0 or more.")]
        [Key(5)]
        public int RowSpan { get; set; }

        [Description("Order of the tile among tiles that are not placed and on a screen too narrow for the grid. " +
                     "Lower values come first.")]
        [Key(6)]
        public double Priority { get; set; }
    }
}
