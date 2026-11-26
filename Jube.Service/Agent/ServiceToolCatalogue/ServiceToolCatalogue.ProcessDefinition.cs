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
using Jube.Service.Repository.ProcessDefinition;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddProcessDefinition(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ProcessDefinitionList", OperationKind.Read, true, false,
                    "Lists the BPMN processes and DMN decision tables in the catalogue with their newest version, its approval state and the version currently approved.",
                    ProcessDefinitionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessDefinitionListVersions", OperationKind.Read, true, false,
                    "Lists every version of one process or decision table with who uploaded, submitted and decided it, its run-as user, required permissions and deployment state.",
                    ProcessDefinitionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessDefinitionGetVersion", OperationKind.Read, true, false,
                    "Returns one version of a process or decision table: its kind, status (draft, pending " +
                    "approval, approved, rejected, deleted or superseded), hash and the document itself.",
                    ProcessDefinitionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessDefinitionListCaseForms", OperationKind.Read, true, false,
                    "Lists the case forms a process can collect from a person, with the case workflow that " +
                    "owns each and the field names a process can map to variables.",
                    ProcessDefinitionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessDefinitionGetElementTemplates", OperationKind.Read, true, false,
                    "Returns the element templates (JSON) the process designer offers for service tasks and " +
                    "events, which say what each Jube step needs configured.",
                    ProcessDefinitionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessDefinitionSubmit", OperationKind.Write, false, false,
                    "Submits a draft version of a process or decision table for approval, naming the Jube user " +
                    "its service tasks will run as and the permissions needed to start it.",
                    ProcessDefinitionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessDefinitionRetract", OperationKind.Write, false, false,
                    "Withdraws a version pending approval back to draft, so it can be edited and submitted " +
                    "again.",
                    ProcessDefinitionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessDefinitionRetire", OperationKind.Write, false, true,
                    "Retires a whole BPMN process definition: its approved versions are marked retired and the " +
                    "engine suspends the definition, so no new instance of it starts.",
                    ProcessDefinitionService.RequiredPermissions)
            ]);
        }
    }
}
