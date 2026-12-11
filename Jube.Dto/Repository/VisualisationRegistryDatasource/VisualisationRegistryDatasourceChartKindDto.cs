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
    public class VisualisationRegistryDatasourceChartKindDto
    {
        [Description("From DatasourceDisplayKind.")]
        [Key(0)]
        public int KindId { get; set; }

        [Description("Name of the chart.")]
        [Key(1)]
        public string Name { get; set; } = string.Empty;

        [Description("What the chart shows and the shape of data it needs.")]
        [Key(2)]
        public string Description { get; set; } = string.Empty;

        [Description("The roles the chart reads, in the order columns are assigned by position.")]
        [Key(3)]
        public List<VisualisationRegistryDatasourceChartRoleDto> Roles { get; set; } = [];
    }
}
