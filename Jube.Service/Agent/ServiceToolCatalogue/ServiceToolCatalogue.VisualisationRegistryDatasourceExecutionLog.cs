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

using Jube.Service.Agent.Models;
using Jube.Service.Repository.VisualisationRegistryDatasourceExecutionLog;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddVisualisationRegistryDatasourceExecutionLog(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceExecutionLogList", OperationKind.Read, true, false,
                    "Lists dashboard datasource executions -- one row per execution of a dashboard datasource or card "
                    + "query -- most recent first, with the datasource, the dashboard, the user, the outcome (Succeeded, "
                    + "Failed or Timed out), the number of records returned, how long it took in milliseconds and, for a "
                    + "failure, an error category (Timeout, RowLimit or Failed, never the error text). The parameter values a user "
                    + "supplied are never shown. Not scoped to any tenant. Supports optional date-range and search filters, "
                    + "not scoped to any tenant. Also accepts samplePercentage (0-100) to draw an unbiased random subset of "
                    + "matching rows instead of the most recent ones.",
                    VisualisationRegistryDatasourceExecutionLogService.RequiredPermissions,
                    VisualisationRegistryDatasourceExecutionLogService.RequiresLandlord));
        }
    }
}