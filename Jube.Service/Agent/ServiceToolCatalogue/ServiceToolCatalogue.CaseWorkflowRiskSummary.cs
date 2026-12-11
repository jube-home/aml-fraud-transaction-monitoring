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
using Jube.Service.Query.CaseWorkflowRiskSummary;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddCaseWorkflowRiskSummary(List<ServiceToolDescriptor> tools)
        {
            tools.Add(new ServiceToolDescriptor(
                "CaseWorkflowRiskSummaryGet", OperationKind.Read, true, false,
                "Returns, for one Case Workflow, whether its statuses let case risk learn and each ranking " +
                "setting with the value in force and whether it is the environment default.",
                CaseWorkflowRiskSummaryService.RequiredPermissions));
        }
    }
}
