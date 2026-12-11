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
using Jube.Service.Repository.SanctionEntryImport;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddSanctionEntryImport(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "SanctionEntryImportList", OperationKind.Read, true, false,
                    "Lists the loads of sanctions lists, newest first: files uploaded for import and lists downloaded by the sanctions loader, each with its status and counts of entries inserted, revived, unchanged, removed and rejected. Landlord only.",
                    SanctionEntryImportService.RequiredPermissions,
                    SanctionEntryImportService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "SanctionEntryImportGet", OperationKind.Read, true, false,
                    "Returns one load of a sanctions list with its status and counts, waiting for an uploaded file to finish importing when asked to. Landlord only.",
                    SanctionEntryImportService.RequiredPermissions,
                    SanctionEntryImportService.RequiresLandlord)
            ]);
        }
    }
}
