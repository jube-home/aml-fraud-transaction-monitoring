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
using Jube.Service.Repository.ProcessInstance;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddProcessInstance(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ProcessInstanceStart", OperationKind.Write, false, false,
                    "Starts one instance of an approved BPMN process on the process engine, for the caller, who must hold every permission the process requires.",
                    ProcessInstanceService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessInstanceGet", OperationKind.Read, true, false,
                    "Traces one process instance: engine state, activities, incidents, the steps Jube ran with outcome codes, and variables.",
                    ProcessInstanceService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessInstanceList", OperationKind.Read, true, false,
                    "Lists the process instances the caller may see, newest first, optionally for one business key such as a case id, with the engine's state for each.",
                    ProcessInstanceService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessInstanceCancel", OperationKind.Write, false, false,
                    "Cancels a running process instance, asking the engine to stop it and recording the " +
                    "reason.",
                    ProcessInstanceService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessInstanceRetryIncident", OperationKind.Write, false, false,
                    "Retries the failed step of a process instance that has an incident, so the engine tries " +
                    "it again.",
                    ProcessInstanceService.RequiredPermissions)
            ]);
        }
    }
}
