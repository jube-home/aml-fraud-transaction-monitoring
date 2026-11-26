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
using Jube.Service.Repository.CaseAnalystAssessment;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddCaseAnalystAssessment(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "CaseAnalystAssessmentList", OperationKind.Read, true, false,
                    "Shows the analyst's own view of how likely a case is to be confirmed: the view that " +
                    "stands now and every view recorded before it, withdrawn ones included, with the computed " +
                    "likelihood in force at the time of each.",
                    CaseAnalystAssessmentService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseAnalystAssessmentRecord", OperationKind.Write, false, false,
                    "Records the caller's own view of a case's likelihood (low, medium or high) with a " +
                    "mandatory reason, beside the computed likelihood.",
                    CaseAnalystAssessmentService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseAnalystAssessmentWithdraw", OperationKind.Write, false, false,
                    "Withdraws an assessment the caller recorded, so that it no longer stands; it stays in the " +
                    "history marked withdrawn.",
                    CaseAnalystAssessmentService.RequiredPermissions)
            ]);
        }
    }
}
