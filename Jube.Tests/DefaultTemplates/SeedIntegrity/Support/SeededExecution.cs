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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Reporting;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using log4net;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Support;

internal static class SeededExecution
{
    public const int RowLimit = 100000;

    public static async Task<Dictionary<string, object>> ParametersAsync(DbContext db, SeededDatabaseSnapshot snapshot,
        VisualisationRegistry registry)
    {
        var parameters = new Dictionary<string, object>();

        foreach (var p in snapshot.Parameters.Where(x => x.VisualisationRegistryId == registry.Id))
        {
            var name = p.Name.Replace(" ", "_");
            var text = p.DefaultValue;

            switch (p.DataTypeId)
            {
                case 1:
                    parameters[name] = text ?? string.Empty;
                    break;
                case 2 when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i):
                    parameters[name] = i;
                    break;
                case 3 when double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var d):
                    parameters[name] = d;
                    break;
                case 4 when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var days):
                    parameters[name] = DateTime.UtcNow.AddDays(days * -1);
                    break;
                case 5 when byte.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var flag):
                    parameters[name] = flag;
                    break;
            }
        }

        if (registry.ContextKindId != ContextParameters.CaseKind)
        {
            return parameters;
        }

        var caseId = await db.GetTable<Jube.Data.Poco.Case>().OrderBy(c => c.Id).Select(c => c.Id)
            .FirstOrDefaultAsync();

        parameters["Id"] = caseId;

        return parameters;
    }

    public static async Task<List<IDictionary<string, object>>> RunAsync(DatabaseFixture fx, string sql,
        Dictionary<string, object> parameters, IReadOnlyDictionary<string, string> allowed, string display)
    {
        using var postgres = new Postgres(fx.ConnectionString, LogManager.GetLogger(typeof(SeededExecution)),
            consumer: "DashboardRows");

        try
        {
            return await postgres.ExecuteWithTableTokenSwitchByNamedParametersAsync(sql, parameters, allowed);
        }
        catch (Npgsql.PostgresException e)
        {
            throw new InvalidOperationException(
                display + " :: " + e.Message + " :: " +
                string.Join(", ", parameters.Select(kv => kv.Key + "=" + kv.Value)), e);
        }
    }

    public static Task<string> AdministratorAsync(DbContext db, int tenantId)
    {
        return db.GetTable<UserInTenant>().Where(u => u.TenantRegistryId == tenantId).OrderBy(u => u.Id)
            .Select(u => u.User).FirstAsync();
    }
}