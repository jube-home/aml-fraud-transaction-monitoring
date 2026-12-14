/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Service.Agent.Models;
using Jube.Service.Repository.ProcessMap;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddProcessMap(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ProcessMapGet", OperationKind.Read, true, false,
                    "Returns the process map of the tenant as data: the Models, Case Workflows, statuses, forms, " +
                    "macros, actions and hooks that start a process, the processes they start and the lines " +
                    "between them, with instances running now and started in the last 24 hours. Optionally for " +
                    "one Model. Data, not the drawn picture.",
                    ProcessMapService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessMapGetByCaseWorkflowGuid", OperationKind.Read, true, false,
                    "Returns the process map of one Case Workflow as data: what starts a process on its statuses, " +
                    "forms, macros, actions and hooks, the processes started and the instances running now and " +
                    "in the last 24 hours. Empty when the Case Workflow is unknown.",
                    ProcessMapService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessMapListCaseStates", OperationKind.Read, true, false,
                    "For up to 200 case ids, says how many process instances are running for each case the caller " +
                    "may see and whether one waits on a process task the caller can take.",
                    ProcessMapService.RequiredPermissions)
            ]);
        }
    }
}