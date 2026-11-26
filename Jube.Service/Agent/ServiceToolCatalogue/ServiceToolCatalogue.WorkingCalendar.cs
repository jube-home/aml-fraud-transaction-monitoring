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
using Jube.Service.Repository.WorkingCalendar;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddWorkingCalendar(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "WorkingCalendarGet", OperationKind.Read, true, false,
                    "Returns the working calendar the tenant's process deadlines are counted in: its time " +
                    "zone, working periods for each weekday and holidays.",
                    WorkingCalendarService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "WorkingCalendarReplace", OperationKind.Write, true, false,
                    "Replaces the tenant's working calendar with the time zone, working periods and holidays " +
                    "given.",
                    WorkingCalendarService.RequiredPermissions)
            ]);
        }
    }
}
