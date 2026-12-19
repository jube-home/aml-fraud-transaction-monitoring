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

using Jube.Data.Context;
using Jube.Dto.Query.VisualisationDashboard;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.VisualisationRegistry;
using Jube.Service.Repository.VisualisationRegistryDatasource;
using Jube.Service.Repository.VisualisationRegistryParameter;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.VisualisationDashboard
{
    public sealed class VisualisationDashboardService
    {
        private static readonly int[] requiredPermissions = [28, 1];
        private readonly VisualisationRegistryService registries;
        private readonly VisualisationRegistryParameterService parameters;
        private readonly VisualisationRegistryDatasourceService tiles;

        private VisualisationDashboardService(VisualisationRegistryService registries,
            VisualisationRegistryParameterService parameters, VisualisationRegistryDatasourceService tiles)
        {
            this.registries = registries;
            this.parameters = parameters;
            this.tiles = tiles;
        }

        public static IReadOnlyList<int> RequiredPermissions => requiredPermissions;

        public static async Task<VisualisationDashboardService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, CancellationToken token = default)
        {
            var registries = await VisualisationRegistryService.CreateAsync(dbContext, userName, log,
                stringLocalizerFactory, serviceChangeBus, token).ConfigureAwait(false);
            var parameters = await VisualisationRegistryParameterService.CreateAsync(dbContext, userName, log,
                stringLocalizerFactory, serviceChangeBus, token).ConfigureAwait(false);
            var tiles = await VisualisationRegistryDatasourceService.CreateAsync(dbContext, userName, log,
                stringLocalizerFactory, serviceChangeBus, dynamicEnvironment, token).ConfigureAwait(false);

            return new VisualisationDashboardService(registries, parameters, tiles);
        }

        public async Task<List<VisualisationDashboardDto>> GetAllAsync(CancellationToken token = default)
        {
            var dashboards = new List<VisualisationDashboardDto>();

            foreach (var registry in await registries.GetActiveOnlyAsync(token).ConfigureAwait(false))
            {
                dashboards.Add(new VisualisationDashboardDto
                {
                    Registry = registry,
                    Parameters = await parameters
                        .GetByVisualisationRegistryIdActiveOnlyAsync(registry.Id, token).ConfigureAwait(false),
                    Tiles = await tiles
                        .GetByVisualisationRegistryIdActiveOnlyAsync(registry.Id, token).ConfigureAwait(false)
                });
            }

            return dashboards;
        }
    }
}
