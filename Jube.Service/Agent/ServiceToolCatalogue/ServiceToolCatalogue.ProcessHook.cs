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
using Jube.Service.Repository.ProcessHook;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddProcessHook(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ProcessHookList", OperationKind.Read, true, false,
                    "Lists the case events: which platform event starts which process, the variable mapping, whether each is enabled, and its start rate and concurrency caps.",
                    ProcessHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessHookListEvents", OperationKind.Read, true, false,
                    "Lists the platform events a case event can listen to and the variables each event exposes to the process it starts.",
                    ProcessHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessHookListProcesses", OperationKind.Read, true, false,
                    "Lists the approved processes a case event can start or wake: case processes and processes with no type.",
                    ProcessHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessHookListByCaseWorkflowId", OperationKind.Read, true, false,
                    "Lists the case events of one case workflow: those that belong to it and the older ones that " +
                    "apply to every case workflow.",
                    ProcessHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessHookGet", OperationKind.Read, true, false,
                    "Returns one case event: the platform event it listens to, its case workflow, whether it starts " +
                    "a new instance or correlates a message into a waiting one, and the variable mapping.",
                    ProcessHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessHookSave", OperationKind.Write, false, false,
                    "Creates a case event, or updates the one whose id is given, so that a platform event (a " +
                    "case created, a status changed and so on) starts a process or correlates a message into " +
                    "one that is waiting. A case workflow is required on create and is fixed afterwards.",
                    ProcessHookService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessHookDelete", OperationKind.Delete, false, true,
                    "Permanently deletes a case event, so the event no longer starts or correlates a " +
                    "process.",
                    ProcessHookService.RequiredPermissions)
            ]);
        }
    }
}
