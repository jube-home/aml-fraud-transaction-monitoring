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
using Jube.Service.BackgroundJobPerformanceCounter;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddBackgroundJobPerformanceCounter(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "BackgroundJobPerformanceCounterList", OperationKind.Read, true, false,
                    "Lists per-minute background job performance rows -- one row per registered background job per " +
                    "node per minute, written even when the job did nothing so a dead or stuck job is visible instead " +
                    "of absent -- most recent first, capped at 100000. Each row carries Alive (1 while the loop or " +
                    "service runs, 0 once it has ended or faulted), Workers, Runs/Failures/Skipped/Items and " +
                    "Total/MaximumMilliseconds for that minute, RunningMilliseconds (how long the cycle in flight had " +
                    "been running at sample time: the stuck detector), ConsecutiveFailures, the last started/" +
                    "completed/failed times and LastError. Supports optional date-range and search (job or instance) filters, not scoped to any tenant. Also accepts samplePercentage (0-100) to " +
                    "draw an unbiased random subset of matching rows instead of the most recent ones.",
                    BackgroundJobPerformanceCounterService.RequiredPermissions,
                    BackgroundJobPerformanceCounterService.RequiresLandlord));
        }
    }
}