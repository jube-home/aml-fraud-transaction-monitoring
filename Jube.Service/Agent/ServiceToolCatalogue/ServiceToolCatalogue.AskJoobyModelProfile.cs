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
using Jube.Service.Repository.AskJoobyModelProfile;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddAskJoobyModelProfile(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "AskJoobyModelProfileList", OperationKind.Read, true, false,
                    "Lists the model profiles: candidate models and the endpoints they are served from, with their reasoning setup, memory tier and prices. Keys are never returned. Landlord only.",
                    AskJoobyModelProfileService.RequiredPermissions,
                    AskJoobyModelProfileService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyModelProfileGet", OperationKind.Read, true, false,
                    "Returns one model profile by its numeric identifier. Landlord only.",
                    AskJoobyModelProfileService.RequiredPermissions,
                    AskJoobyModelProfileService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyModelProfileGetByGuid", OperationKind.Read, true, false,
                    "Returns one model profile by its guid. Landlord only.",
                    AskJoobyModelProfileService.RequiredPermissions,
                    AskJoobyModelProfileService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyModelProfileValidate", OperationKind.Read, true, false,
                    "Checks a model profile without saving it and returns the findings. Landlord only.",
                    AskJoobyModelProfileService.RequiredPermissions,
                    AskJoobyModelProfileService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyModelProfileCreate", OperationKind.Write, false, false,
                    "Creates a model profile. The key is set separately in the page and never through an agent. Landlord only.",
                    AskJoobyModelProfileService.RequiredPermissions,
                    AskJoobyModelProfileService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyModelProfileUpdate", OperationKind.Write, true, false,
                    "Changes a model profile. Landlord only.",
                    AskJoobyModelProfileService.RequiredPermissions,
                    AskJoobyModelProfileService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "AskJoobyModelProfileDelete", OperationKind.Delete, true, true,
                    "Removes a model profile and its stored key. Refused while a run of it is active. Landlord only.",
                    AskJoobyModelProfileService.RequiredPermissions,
                    AskJoobyModelProfileService.RequiresLandlord)
            ]);
        }
    }
}
