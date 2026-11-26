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

namespace Jube.Dto.Query.Graph
{
    [MessagePackObject]
    public class GraphNodeTagDto
    {
        [Description("The tag name.")]
        [Key(0)]
        public string? Tag { get; set; }

        [Description("Hops from the node to the nearest node carrying the tag; 0 when the node itself carries it.")]
        [Key(1)]
        public int Distance { get; set; }

        [Description("Number of nodes carrying the tag within one hop.")]
        [Key(2)]
        public int Within1 { get; set; }

        [Description("Number of nodes carrying the tag within two hops.")]
        [Key(3)]
        public int Within2 { get; set; }

        [Description("Number of nodes carrying the tag within three hops.")]
        [Key(4)]
        public int Within3 { get; set; }
    }
}
