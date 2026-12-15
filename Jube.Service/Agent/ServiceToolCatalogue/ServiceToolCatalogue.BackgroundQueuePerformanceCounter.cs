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
using Jube.Service.BackgroundQueuePerformanceCounter;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddBackgroundQueuePerformanceCounter(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "BackgroundQueuePerformanceCounterList", OperationKind.Read, true, false,
                    "Lists per-minute background queue rows -- one row per registered in-memory queue, buffer, backlog or "
                    + "gauge per node per minute, written even when the queue was empty so a growing or dropping queue is "
                    + "visible instead of absent. Each row carries Depth (items waiting at sample time), MaximumDepth (the "
                    + "highest seen in the minute where the queue tracks it), Enqueued, Dequeued and Dropped for the minute "
                    + "(zero where the queue does not count them) and OldestMilliseconds (age of the oldest waiting item, "
                    + "empty where unknown). Queues include CaseNarrativeRefreshQueue, WafAttackCapture, "
                    + "ApplicationLogCapture, the ProcessOutbox Pending, Processing and Dead backlogs, the AMQP queue "
                    + "backlogs and consumer counts, and the database ConnectionPool Busy, Idle and Max gauges. Supports "
                    + "optional date-range and search filters, not scoped to any tenant. Also accepts samplePercentage "
                    + "(0-100) to draw an unbiased random subset of matching rows instead of the most recent ones.",
                    BackgroundQueuePerformanceCounterService.RequiredPermissions,
                    BackgroundQueuePerformanceCounterService.RequiresLandlord));
        }
    }
}