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
    public class GraphPathDto
    {
        [Description("Number of edges on the path.")]
        [Key(0)]
        public int Hops { get; set; }

        [Description("The product of the weights of the edges on the path; a higher value is a stronger connection.")]
        [Key(1)]
        public double Weight { get; set; }

        [Description("Identifiers of the nodes along the path, from the first node to the last.")]
        [Key(2)]
        public List<long> NodeIds { get; set; } = [];

        [Description("Identifiers of the edges along the path, in the same order.")]
        [Key(3)]
        public List<long> EdgeIds { get; set; } = [];

        [Description("A one-line reading of the path in the caller's language.")]
        [Key(4)]
        public string? Sentence { get; set; }

    }
}
