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
using Jube.Dto.Interfaces;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.TreeChildren
{
    [Description("A child node of a Visualisation Registry tree (datasource or parameter). Colour is 'green' for " +
                 "an active node and 'red' otherwise.")]
    [MessagePackObject]
    public class TreeChildrenVisualisationRegistryDto : ITreeChild
    {
        [Description("Integer Id of the parent Visualisation Registry (0 when the child has none).")]
        [Key(0)]
        public int VisualisationRegistryId { get; set; }

        [Description("Integer Id of the child row.")]
        [Key(1)]
        public int Key { get; set; }

        [Description("Name of the child row.")]
        [Key(2)]
        public string? Name { get; set; }

        [Description("'green' when the child is active, otherwise 'red'.")]
        [Key(3)]
        public string? Color { get; set; }
    }
}