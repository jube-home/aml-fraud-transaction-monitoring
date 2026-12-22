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
using Jube.Service.DynamicSqlPerformanceCounter;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddDynamicSqlPerformanceCounter(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "DynamicSqlPerformanceCounterList", OperationKind.Read, true, false,
                    "Lists per-minute dynamic SQL performance rows -- one row per consumer (AskJooby, DashboardCard, " +
                    "CaseForm, FormValidator and so on) per node per minute, written only when the consumer ran a " +
                    "statement through the guarded read only executor -- most recent first, capped at 100000. Each " +
                    "row carries Executions, Failures, Timeouts, Cancellations, RowLimitHits, Rows and " +
                    "Total/MaximumMilliseconds, never SQL text or parameter values. Answers which caller is slow, " +
                    "failing or timing out. Supports optional date-range and search (consumer or instance) filters, not scoped to any tenant. Also accepts samplePercentage (0-100) to draw an unbiased " +
                    "random subset of matching rows instead of the most recent ones.",
                    DynamicSqlPerformanceCounterService.RequiredPermissions,
                    DynamicSqlPerformanceCounterService.RequiresLandlord));
        }
    }
}