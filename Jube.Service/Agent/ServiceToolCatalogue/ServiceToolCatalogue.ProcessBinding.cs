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
using Jube.Service.Repository.ProcessBinding;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddProcessBinding(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ProcessBindingList", OperationKind.Read, true, false,
                    "Lists the processes attached to case workflow forms, macros and statuses: which entity, which process, whether it is enabled and how its variables are mapped.",
                    ProcessBindingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessBindingGet", OperationKind.Read, true, false,
                    "Returns the process attached to one case workflow form, macro or status, or nothing when none is.",
                    ProcessBindingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessBindingListByEntityGuid", OperationKind.Read, true, false,
                    "Lists the process bindings attached to one case workflow form, macro, status, action or " +
                    "case workflow, with their mode, process, variable mapping and whether each is enabled.",
                    ProcessBindingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessBindingGetById", OperationKind.Read, true, false,
                    "Returns one process binding by its numeric identifier.",
                    ProcessBindingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessBindingListDecisions", OperationKind.Read, true, false,
                    "Lists the decisions a binding on one entity can take (for example approve or reject on a " +
                    "form), with the numeric id each is saved under.",
                    ProcessBindingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessBindingListProcesses", OperationKind.Read, true, false,
                    "Lists the approved processes a binding may start, by definition key, name and type.",
                    ProcessBindingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessBindingListProcessesByEntityGuid", OperationKind.Read, true, false,
                    "Lists the approved processes that can be bound to one entity: approval processes for a model, " +
                    "case processes and processes with no type for a case workflow entity.",
                    ProcessBindingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessBindingSave", OperationKind.Write, false, false,
                    "Creates a process binding, or updates the one whose id is given, so that using a case " +
                    "workflow entity (submitting a form, running a macro, moving into a status) starts a " +
                    "process or waits for its decision.",
                    ProcessBindingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessBindingDeleteById", OperationKind.Delete, false, true,
                    "Permanently deletes one process binding, so the entity no longer starts or waits for a " +
                    "process.",
                    ProcessBindingService.RequiredPermissions)
            ]);
        }
    }
}
