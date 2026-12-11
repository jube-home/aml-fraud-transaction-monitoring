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
using Jube.Service.Repository.ProcessBacktest;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddProcessBacktest(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ProcessBacktestListScopes", OperationKind.Read, true, false,
                    "Lists the case workflows a process backtest may sample cases from.",
                    ProcessBacktestService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessBacktestRun", OperationKind.Read, true, false,
                    "Replays a process document over a sample of existing cases and reports the paths it would " +
                    "have taken and how often, without starting an instance or changing a case.",
                    ProcessBacktestService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessBacktestRunVersion", OperationKind.Read, true, false,
                    "Replays a stored version of a process over a sample of existing cases and reports the paths " +
                    "it would have taken and how often, without starting an instance or changing a case. No " +
                    "document is sent.",
                    ProcessBacktestService.RequiredPermissions)
            ]);
        }
    }
}
