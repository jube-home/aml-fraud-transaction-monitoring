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
using Jube.Dto.Repository.VisualisationRegistry;
using Jube.Dto.Repository.VisualisationRegistryDatasource;
using Jube.Dto.Repository.VisualisationRegistryParameter;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.VisualisationDashboard
{
    [MessagePackObject]
    public class VisualisationDashboardDto
    {
        [Description("The active Visualisation Registry the configuration belongs to.")]
        [Key(0)]
        public VisualisationRegistryDto Registry { get; set; } = new();

        [Description("The active parameters of the dashboard.")]
        [Key(1)]
        public List<VisualisationRegistryParameterDto> Parameters { get; set; } = [];

        [Description("The active datasources of the dashboard, one per tile. No card values are included.")]
        [Key(2)]
        public List<VisualisationRegistryDatasourceDto> Tiles { get; set; } = [];
    }
}
