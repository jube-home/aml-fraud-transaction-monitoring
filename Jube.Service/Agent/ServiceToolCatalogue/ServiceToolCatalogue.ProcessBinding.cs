/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Service.Agent.Models;
using Jube.Service.Repository.ProcessBinding;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddProcessBinding(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ProcessBindingList", OperationKind.Read, true, false,
                    "Lists the processes attached to case workflow forms, macros and statuses: which entity, which process, whether it is enabled and how its variables are mapped.",
                    ProcessBindingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessBindingGet", OperationKind.Read, true, false,
                    "Returns the process attached to one case workflow form, macro or status, or nothing when none is.",
                    ProcessBindingService.RequiredPermissions)
            ]);
        }
    }
}
