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
using Jube.Service.Repository.CaseDecisionRequest;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddCaseDecisionRequest(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "CaseDecisionRequestList", OperationKind.Read, true, false,
                    "Lists the decisions on cases that were asked for and are being driven to a final state by a process rather than taking effect at once, optionally for one case, state or kind, with what was asked, by whom and whether each is pending, applied, rejected, expired, failed or withdrawn.",
                    CaseDecisionRequestService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseDecisionRequestGet", OperationKind.Read, true, false,
                    "Returns one decision request with exactly what it would apply, who asked, its state and the process instance driving it.",
                    CaseDecisionRequestService.RequiredPermissions)
            ]);
        }
    }
}
