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
using Jube.Service.Repository.ArchiveKeyReindex;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddArchiveKeyReindex(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ArchiveKeyReindexList", OperationKind.Read, true, false,
                    "Lists the Archive Keys records, one per flagged field, with the model, the field, its status (awaiting synchronisation, pending, running, indexed, failed, retired), how far the build has got as a percentage and the counts from its last build. The platform owner sees every tenant.",
                    ArchiveKeyReindexService.RequiredPermissions,
                    ArchiveKeyReindexService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "ArchiveKeyReindexGet", OperationKind.Read, true, false,
                    "Returns one Archive Keys record with its status, progress and counts, optionally waiting up to 150 seconds for its build to finish so a build can be followed in one call.",
                    ArchiveKeyReindexService.RequiredPermissions,
                    ArchiveKeyReindexService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "ArchiveKeyReindexRequest", OperationKind.Write, false, false,
                    "Asks for the Archive Keys of one field to be built again from the archived transactions. Only an indexed or failed field can be asked again; it goes back to pending and the background job is woken. Landlord only.",
                    ArchiveKeyReindexService.RequestRequiredPermissions,
                    ArchiveKeyReindexService.RequestRequiresLandlord)
            ]);
        }
    }
}
