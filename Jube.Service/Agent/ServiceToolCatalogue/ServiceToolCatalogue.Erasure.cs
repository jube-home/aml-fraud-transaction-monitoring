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
using Jube.Service.Repository.Erasure;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddErasure(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ErasureList", OperationKind.Read, true, false,
                    "Lists the erasure requests of the caller's tenant with their state, the subject and who " +
                    "asked.",
                    ErasureService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ErasurePreview", OperationKind.Read, true, false,
                    "Counts what an erasure of one subject would meet, without erasing or recording anything, " +
                    "and says whether it would be refused: under legal hold, an open case, inside the " +
                    "retention minimum, or nothing found.",
                    ErasureService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ErasureRequest", OperationKind.Write, false, false,
                    "Asks for the archived data of one subject to be erased, with the reason (for example a " +
                    "data subject request reference).",
                    ErasureService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ErasureRetract", OperationKind.Write, false, false,
                    "Withdraws the caller's own pending erasure request before it is decided.",
                    ErasureService.RequiredPermissions)
            ]);
        }
    }
}
