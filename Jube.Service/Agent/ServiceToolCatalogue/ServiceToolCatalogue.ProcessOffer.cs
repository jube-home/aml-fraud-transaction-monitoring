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
using Jube.Service.Repository.ProcessOffer;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddProcessOffer(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ProcessOfferListByEntity", OperationKind.Read, true, false,
                    "Lists the processes offered to people on one case workflow entity, in the order they are " +
                    "shown.",
                    ProcessOfferService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessOfferForCase", OperationKind.Read, true, false,
                    "Lists the processes an analyst may start on one case, with the case form each collects " +
                    "when started, as the case page offers them.",
                    ProcessOfferService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessOfferReplace", OperationKind.Write, true, false,
                    "Replaces the whole list of processes offered on one case workflow entity with the keys " +
                    "given, in that order.",
                    ProcessOfferService.RequiredPermissions)
            ]);
        }
    }
}
