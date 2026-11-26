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
    public class GraphFlowTrancheDto
    {
        [Description("Number of hops from the starting node to where this tranche ends.")]
        [Key(0)]
        public int Depth { get; set; }

        [Description("When the tranche arrived at the node reached (UTC).")]
        [Key(1)]
        public DateTimeOffset At { get; set; }

        [Description("The amount carried along this path.")]
        [Key(2)]
        public double Amount { get; set; }

        [Description("Identifier of the node the tranche reached.")]
        [Key(3)]
        public long NodeId { get; set; }

        [Description("Identifiers of the nodes along the path, from the starting node to the node reached.")]
        [Key(4)]
        public List<long> NodeIds { get; set; } = [];

        [Description("Identifiers of the edges along the path, in the same order.")]
        [Key(5)]
        public List<long> EdgeIds { get; set; } = [];

        [Description("Archive identifiers of the transactions that moved the tranche, one per hop.")]
        [Key(6)]
        public List<long> ArchiveIds { get; set; } = [];

    }
}
