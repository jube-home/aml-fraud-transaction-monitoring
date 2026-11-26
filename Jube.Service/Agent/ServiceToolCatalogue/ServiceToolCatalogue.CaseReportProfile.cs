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
        static partial void AddCaseReportProfile(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "CaseReportProfileList", OperationKind.Read, true, false,
                    "Lists the report profiles a regulatory report can be started from, each with its name, " +
                    "current version and description.",
                    CaseReportProfileService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseReportProfileGet", OperationKind.Read, true, false,
                    "Returns one report profile's template, schema documents and code lists at its current " +
                    "version.",
                    CaseReportProfileService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseReportProfileImport", OperationKind.Write, false, false,
                    "Imports a report profile (the FIU template, its XSD schemas and code lists) as a new " +
                    "version of the profile of that name; earlier versions stay in use by reports already " +
                    "started on them.",
                    CaseReportProfileService.RequiredPermissions)
            ]);
        }
    }
}
