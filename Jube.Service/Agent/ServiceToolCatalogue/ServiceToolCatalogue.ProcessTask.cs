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
using Jube.Service.Repository.ProcessTask;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddProcessTask(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ProcessTaskList", OperationKind.Read, true, false,
                    "Lists the process tasks open to the caller (assigned to them or to a role they hold), " +
                    "each with the case it is about and when it was created.",
                    ProcessTaskService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessTaskGetDiagram", OperationKind.Read, true, false,
                    "Returns the BPMN diagram of the version of the process a task belongs to, and the " +
                    "activity that is waiting for it.",
                    ProcessTaskService.RequiredPermissions)
            ]);
        }
    }
}
