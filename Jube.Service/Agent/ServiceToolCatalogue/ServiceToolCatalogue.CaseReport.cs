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
using Jube.Service.Repository.CaseReport;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddCaseReport(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "CaseReportListByCaseId", OperationKind.Read, true, false,
                    "Lists the regulatory reports (such as a suspicious activity report) started on a case, " +
                    "each with its state, profile, version and FIU reference once submitted.",
                    CaseReportService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseReportListAwaitingApproval", OperationKind.Read, true, false,
                    "Lists the regulatory reports waiting for an approver's decision across the caller's " +
                    "cases.",
                    CaseReportService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseReportGet", OperationKind.Read, true, false,
                    "Returns one regulatory report with its state, the fields entered, the validation issues " +
                    "found and its history of versions, approvals and FIU feedback.",
                    CaseReportService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseReportStart", OperationKind.Write, false, false,
                    "Starts a new regulatory report on a case from an imported report profile, in the Draft " +
                    "state.",
                    CaseReportService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseReportSave", OperationKind.Write, false, false,
                    "Saves the fields an analyst entered for the current version of a Draft report, replacing " +
                    "the fields saved before.",
                    CaseReportService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseReportBuildXml", OperationKind.Write, false, false,
                    "Checks a Draft report against its profile's schemas and builds the FIU XML from the case, " +
                    "the narrative and the fields saved.",
                    CaseReportService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseReportRequestApproval", OperationKind.Write, false, false,
                    "Sends a Validated report for approval, moving it to Pending approval.",
                    CaseReportService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseReportWithdraw", OperationKind.Write, false, false,
                    "Withdraws a report that has not been submitted, so that it is not filed.",
                    CaseReportService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseReportNewVersion", OperationKind.Write, false, false,
                    "Starts the next version of a report the FIU rejected, copying the fields of the version " +
                    "rejected into a new Draft so they can be corrected and sent again.",
                    CaseReportService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseReportRecordSubmission", OperationKind.Write, false, false,
                    "Records that an approved report was filed with the FIU, with the reference the FIU gave, " +
                    "and places the case under legal hold.",
                    CaseReportService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseReportRecordFeedback", OperationKind.Write, false, false,
                    "Records what the FIU said about a submitted report: acknowledged, rejected or asking for " +
                    "information, with the message and the field it pointed at.",
                    CaseReportService.RequiredPermissions)
            ]);
        }
    }
}
