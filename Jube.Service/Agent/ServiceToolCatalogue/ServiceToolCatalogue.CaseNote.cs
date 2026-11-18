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
using Jube.Service.Repository.CaseNote;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddCaseNote(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "CaseNoteInsert", OperationKind.Write, false, false,
                    "Adds a note to a case, filed against a CaseWorkflowAction; dispatches that action's " +
                    "notification/webhook if enabled. Optionally carries the sources it relies on (real http or " +
                    "https addresses actually retrieved, never invented). Notes are append-only.",
                    CaseNoteService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseNoteValidate", OperationKind.Read, true, false,
                    "Validates a Case Note without saving it and returns every failure.",
                    CaseNoteService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseNoteListByCaseKeyValue", OperationKind.Read, true, false,
                    "Lists case notes for a Case Key/Value pair, newest first, scoped to the caller's tenant.",
                    CaseNoteService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseNoteSetFinding", OperationKind.Write, true, false,
                    "Marks one of the caller's own notes as a finding, or clears the mark. Notes written by " +
                    "AskJooby or the system cannot be changed.",
                    CaseNoteService.RequiredPermissions)
            ]);
        }
    }
}