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


using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Seeding;
using Jube.Dto.Options;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetDefaultProvisionStateQuery
{
    public class GetDefaultProvisionStateQuery(DbContext dbContext)
    {
        public async Task<GetDefaultProvisionStateQueryDto> ExecuteAsync(int tenantRegistryId, DefaultArea area,
            CancellationToken token = default)
        {
            var (script, statement) = area switch
            {
                DefaultArea.Visualisation => (DefaultProvisionSql.Visualisation,
                    "SELECT pg_temp.default_visualisation_preview(@tenant)::text"),
                DefaultArea.Process => (DefaultProvisionSql.Process,
                    "SELECT pg_temp.default_process_preview(@tenant)::text"),
                DefaultArea.Role => (DefaultProvisionSql.Role, "SELECT pg_temp.default_role_preview(@tenant)::text"),
                DefaultArea.WorkingCalendar => (DefaultProvisionSql.WorkingCalendar,
                    "SELECT pg_temp.default_working_calendar_preview(@tenant)::text"),
                _ => throw new ArgumentOutOfRangeException(nameof(area), area, null)
            };

            var json = await DefaultProvisionCopy.ExecuteAsync(dbContext, script, statement, token,
                new DataParameter("tenant", tenantRegistryId, DataType.Int32)).ConfigureAwait(false);

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            return new GetDefaultProvisionStateQueryDto
            {
                Templates = root.GetProperty("templates").GetInt32(),
                Pristine = root.GetProperty("pristine").GetInt32(),
                Edited = root.GetProperty("edited").GetInt32(),
                Missing = root.GetProperty("missing").GetInt32(),
                EditedNames = [.. root.GetProperty("editedNames").EnumerateArray().Select(s => s.GetString())]
            };
        }
    }
}
