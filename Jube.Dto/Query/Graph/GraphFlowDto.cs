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
    public class GraphFlowDto
    {
        [Description("True when the money was followed forward from the node, false when it was traced backward.")]
        [Key(0)]
        public bool Forward { get; set; }

        [Description("The nodes and edges the money passed through, for drawing.")]
        [Key(1)]
        public GraphNeighbourhoodDto Graph { get; set; } = new();

        [Description("One entry per amount followed along one path, in the order found.")]
        [Key(2)]
        public List<GraphFlowTrancheDto> Tranches { get; set; } = [];

        [Description(
            "Identifiers of the nodes the money passed through on the way, the starting node excluded, ascending.")]
        [Key(3)]
        public List<long> PassThroughNodeIds { get; set; } = [];

        [Description("One-line readings of the flow in the caller's language.")]
        [Key(4)]
        public List<string> Sentences { get; set; } = [];
    }
}