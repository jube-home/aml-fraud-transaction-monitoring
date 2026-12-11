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

namespace Jube.Dto.Repository.GraphRegistryEdge
{
    [MessagePackObject]
    public class GraphRegistryEdgeNodeDto
    {
        [Description("The node name an edge of this graph files values under.")]
        [Key(0)]
        public string? Key { get; set; }

        [Description("The node name followed by the fields that feed it.")]
        [Key(1)]
        public string? Label { get; set; }

        [Description("The request fields filed under the node.")]
        [Key(2)]
        public List<string> Fields { get; set; } = [];

        [Description("The models whose edges feed the node.")]
        [Key(3)]
        public List<string> Models { get; set; } = [];
    }
}
