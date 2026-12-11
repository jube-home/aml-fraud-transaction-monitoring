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
using Jube.Service.Repository.DefaultProvision;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddDefaultProvision(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "DefaultProvisionVisualisationState", OperationKind.Read, true, false,
                    "Returns whether the default dashboards of the report library have been provisioned for the tenant, who did it and when, and what a reset would do: how many are still as shipped, how many a person has changed and how many are missing. Changes nothing.",
                    DefaultProvisionService.VisualisationStateRequiredPermissions,
                    DefaultProvisionService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "DefaultProvisionVisualisationProvision", OperationKind.Write, false, false,
                    "Copies the default dashboards of the report library into the tenant, once. The copies are granted to the caller's own role. A tenant that has already been provisioned cannot be provisioned again and must reset instead. Nothing is removed.",
                    DefaultProvisionService.VisualisationRequiredPermissions,
                    DefaultProvisionService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "DefaultProvisionVisualisationReset", OperationKind.Write, false, true,
                    "Brings the tenant's provisioned default dashboards back to what the platform ships. Unchanged default dashboards are replaced with a fresh copy, a default dashboard a person changed is kept as the tenant's own renamed copy with a fresh default beside it, so nothing a person changed is lost, deleted defaults come back, and a dashboard a person created is never touched. Only for a tenant that has already been provisioned.",
                    DefaultProvisionService.VisualisationRequiredPermissions,
                    DefaultProvisionService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "DefaultProvisionProcessState", OperationKind.Read, true, false,
                    "Returns whether the default processes and decision tables of the process library have been provisioned for the tenant, who did it and when, and what a reset would do: how many are still as shipped, how many a person has changed and how many are missing. Changes nothing.",
                    DefaultProvisionService.ProcessStateRequiredPermissions,
                    DefaultProvisionService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "DefaultProvisionProcessProvision", OperationKind.Write, false, false,
                    "Copies the default processes and decision tables of the process library into the tenant, once. The copies arrive approved, as version 1. A tenant that has already been provisioned cannot be provisioned again and must reset instead. Nothing is removed.",
                    DefaultProvisionService.ProcessRequiredPermissions,
                    DefaultProvisionService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "DefaultProvisionProcessReset", OperationKind.Write, false, true,
                    "Brings the tenant's provisioned default processes back to what the platform ships. Unchanged default processes are replaced with a fresh approved version, a default process a person edited, suspended or retired stays exactly where it is under its own key, unrenamed and reported as kept, because other processes call a process by its key, so nothing a person changed is lost, deleted defaults come back, and a process a person created is never touched. Only for a tenant that has already been provisioned.",
                    DefaultProvisionService.ProcessRequiredPermissions,
                    DefaultProvisionService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "DefaultProvisionRoleState", OperationKind.Read, true, false,
                    "Returns whether the default security roles with their permissions have been provisioned for the tenant, who did it and when, and what a reset would do: how many are still as shipped, how many a person has changed and how many are missing. Changes nothing.",
                    DefaultProvisionService.RoleStateRequiredPermissions,
                    DefaultProvisionService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "DefaultProvisionRoleProvision", OperationKind.Write, false, false,
                    "Copies the default security roles with their permissions into the tenant, once. Refused unless the caller holds every permission the default roles carry. A tenant that has already been provisioned cannot be provisioned again and must reset instead. Nothing is removed.",
                    DefaultProvisionService.RoleRequiredPermissions,
                    DefaultProvisionService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "DefaultProvisionRoleReset", OperationKind.Write, false, true,
                    "Brings the tenant's provisioned default security roles back to what the platform ships. Each default role gets its default permissions and its default name back, its users stay in it, a locked role is left as it is, a deleted default role is created again, and a role a person created is never touched. Only for a tenant that has already been provisioned.",
                    DefaultProvisionService.RoleRequiredPermissions,
                    DefaultProvisionService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "DefaultProvisionWorkingCalendarState", OperationKind.Read, true, false,
                    "Returns whether the default working calendar that process deadlines are counted in have been provisioned for the tenant, who did it and when, and what a reset would do: how many are still as shipped, how many a person has changed and how many are missing. Changes nothing.",
                    DefaultProvisionService.WorkingCalendarStateRequiredPermissions,
                    DefaultProvisionService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "DefaultProvisionWorkingCalendarProvision", OperationKind.Write, false, false,
                    "Copies the default working calendar that process deadlines are counted in into the tenant, once. A calendar the tenant already has is adopted as it stands. A tenant that has already been provisioned cannot be provisioned again and must reset instead. Nothing is removed.",
                    DefaultProvisionService.WorkingCalendarRequiredPermissions,
                    DefaultProvisionService.RequiresLandlord),
                new ServiceToolDescriptor(
                    "DefaultProvisionWorkingCalendarReset", OperationKind.Write, false, true,
                    "Brings the tenant's provisioned default working calendar back to what the platform ships. The working hours go back to the standard week, the time zone and the holidays are kept as they are, and a calendar a person created is never touched. Only for a tenant that has already been provisioned.",
                    DefaultProvisionService.WorkingCalendarRequiredPermissions,
                    DefaultProvisionService.RequiresLandlord)
            ]);
        }
    }
}
