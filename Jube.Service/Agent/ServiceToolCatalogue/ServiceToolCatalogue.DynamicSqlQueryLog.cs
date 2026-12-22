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
using Jube.Service.Repository.DynamicSqlQueryLog;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddDynamicSqlQueryLog(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "DynamicSqlQueryLogList", OperationKind.Read, true, false,
                    "Lists Ask Jooby SQL query log rows -- one row per statement Ask Jooby ran against the read-only SQL "
                    + "executor -- most recent first, with the user, the outcome (Succeeded, Failed or Timed out), the "
                    + "number of rows returned and how long it took in milliseconds. The SQL text, its parameters and the "
                    + "database error message are deliberately not shown: they belong to the user's own conversation and "
                    + "can contain personal data. Not scoped to any tenant. Supports optional date-range and search "
                    + "filters, not scoped to any tenant. Also accepts samplePercentage (0-100) to draw an unbiased random "
                    + "subset of matching rows instead of the most recent ones.",
                    DynamicSqlQueryLogService.RequiredPermissions,
                    DynamicSqlQueryLogService.RequiresLandlord));
        }
    }
}