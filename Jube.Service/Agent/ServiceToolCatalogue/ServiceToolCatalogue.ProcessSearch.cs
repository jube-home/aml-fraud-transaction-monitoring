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
using Jube.Service.Repository.ProcessSearch;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddProcessSearch(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ProcessSearchList", OperationKind.Read, true, false,
                    "Searches process instances by state (running, completed or all), process, business key, " +
                    "case, starter, who they wait on, step, overdue and incident, and returns the matches, " +
                    "capped by the optional limit.",
                    ProcessSearchService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessSearchGetStatistics", OperationKind.Read, true, false,
                    "Counts, for every process and each of its steps, the instances running, overdue and with " +
                    "an incident, instances finished in the last 24 hours and the average minutes a step " +
                    "takes.",
                    ProcessSearchService.RequiredPermissions)
            ]);
        }
    }
}
