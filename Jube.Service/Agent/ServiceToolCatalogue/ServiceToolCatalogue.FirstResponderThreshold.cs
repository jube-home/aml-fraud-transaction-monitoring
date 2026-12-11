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
using Jube.Service.Repository.FirstResponderThreshold;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddFirstResponderThreshold(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "FirstResponderThresholdList", OperationKind.Read, true, false,
                    "Lists the threshold of every first responder check: its default, any override, the threshold in force and whether the check is evaluated or switched off. Landlord only.",
                    FirstResponderThresholdService.RequiredPermissions,
                    FirstResponderThresholdService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "FirstResponderThresholdVersions", OperationKind.Read, true, false,
                    "Lists the history of changes to the threshold of one first responder check, newest first, with who made each change, when and why. Landlord only.",
                    FirstResponderThresholdService.RequiredPermissions,
                    FirstResponderThresholdService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "FirstResponderThresholdSet", OperationKind.Write, false, false,
                    "Sets the threshold of one first responder check in place of its default, or switches the check off, for the whole installation, with a note saying why. Landlord only.",
                    FirstResponderThresholdService.RequiredPermissions,
                    FirstResponderThresholdService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "FirstResponderThresholdReset", OperationKind.Write, false, false,
                    "Resets one first responder check to its default threshold and switches it back on, with a note saying why. Landlord only.",
                    FirstResponderThresholdService.RequiredPermissions,
                    FirstResponderThresholdService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "FirstResponderThresholdRevert", OperationKind.Write, false, false,
                    "Restores the threshold an earlier version of one first responder check set, with a note saying why. Landlord only.",
                    FirstResponderThresholdService.RequiredPermissions,
                    FirstResponderThresholdService.RequiresLandlord)
            ]);
        }
    }
}
