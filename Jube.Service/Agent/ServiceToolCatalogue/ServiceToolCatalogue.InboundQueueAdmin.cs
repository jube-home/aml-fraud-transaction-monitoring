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
using Jube.Service.Query.InboundQueue;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddInboundQueueAdmin(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "InboundQueueAdminGetDepth", OperationKind.Read, true, false,
                    "Counts the transactions in the inbound queue by state: waiting (including those delayed " +
                    "for a retry), being processed by an engine node, and dead.",
                    InboundQueueAdminService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "InboundQueueAdminListDead", OperationKind.Read, true, false,
                    "Lists the queued transactions that gave up after the maximum attempts and wait for an " +
                    "operator, with the model, the attempts made and a short reason.",
                    InboundQueueAdminService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "InboundQueueAdminRequeue", OperationKind.Write, true, false,
                    "Puts one dead queued transaction back in the queue to be tried again.",
                    InboundQueueAdminService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "InboundQueueAdminDelete", OperationKind.Delete, false, true,
                    "Permanently discards one dead queued transaction, which is then never processed.",
                    InboundQueueAdminService.RequiredPermissions)
            ]);
        }
    }
}
