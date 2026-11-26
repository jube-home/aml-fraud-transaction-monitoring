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
using Jube.Service.Repository.ProcessMonitoring;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddProcessMonitoring(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "ProcessMonitoringGetEngineStatus", OperationKind.Read, true, false,
                    "Reports the process engine's health and load, the external task backlog, the event queue and dead letters, step outcomes, hooks and per-process counts in one view.",
                    ProcessMonitoringService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessMonitoringGetBacklog", OperationKind.Read, true, false,
                    "Lists the external task backlog per topic with tasks waiting, tasks held by a worker and the oldest wait in seconds.",
                    ProcessMonitoringService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessMonitoringListOutbox", OperationKind.Read, true, false,
                    "Lists the events waiting to be matched to process hooks, optionally by status, with attempts, reason codes and hooks fired; dead rows need a person.",
                    ProcessMonitoringService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessMonitoringListEmission", OperationKind.Read, true, false,
                    "Lists the attempts to hand platform events to the process machinery, optionally only failures or one business key, each with the event as it was.",
                    ProcessMonitoringService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessMonitoringGetMetrics", OperationKind.Read, true, false,
                    "Returns this node's process counters since it started: instances started, steps by outcome and events handled, held back, retried or dead.",
                    ProcessMonitoringService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "ProcessMonitoringRequeueOutbox", OperationKind.Write, true, false,
                    "Puts one dead process outbox row (an event that gave up after its attempts) back to be " +
                    "sent again.",
                    ProcessMonitoringService.RequiredPermissions)
            ]);
        }
    }
}
