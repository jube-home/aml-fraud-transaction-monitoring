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
    public class GraphPathsDto
    {
        [Description("The node the paths start at.")]
        [Key(0)]
        public GraphNodeDto? From { get; set; }

        [Description("The node the paths end at.")]
        [Key(1)]
        public GraphNodeDto? To { get; set; }

        [Description("The paths found between the two nodes. Empty when none was found within the limits.")]
        [Key(2)]
        public List<GraphPathDto> Paths { get; set; } = [];

        [Description("Every node that lies on one of the paths, for drawing.")]
        [Key(3)]
        public List<GraphNodeDto> Nodes { get; set; } = [];

        [Description("Every edge that lies on one of the paths, for drawing.")]
        [Key(4)]
        public List<GraphEdgeDto> Edges { get; set; } = [];

        [Description("One-line readings of the paths in the caller's language, one per path.")]
        [Key(5)]
        public List<string> Sentences { get; set; } = [];

    }
}
