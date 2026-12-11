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


using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Extensions;
using Jube.Data.Repository.Models;
using LinqToDB.Data;

namespace Jube.Data.Helpers
{
    internal static class DefaultProvisionCopy
    {
        internal static Task<string> ExecuteAsync(DbContext dbContext, string script, string statement,
            CancellationToken token, params DataParameter[] parameters)
        {
            return dbContext.InTransactionAsync(async () =>
            {
                await dbContext.ExecuteAsync(script, token).ConfigureAwait(false);

                return await dbContext.ExecuteAsync<string>(statement, token, parameters).ConfigureAwait(false);
            }, token);
        }

        internal static async Task<DefaultProvisionOutcome> CopyAsync(DbContext dbContext, string script,
            string statement, CancellationToken token, params DataParameter[] parameters)
        {
            var json = await ExecuteAsync(dbContext, script, statement, token, parameters).ConfigureAwait(false);

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            return new DefaultProvisionOutcome
            {
                Copied = root.GetProperty("copied").GetInt32(),
                Replaced = root.GetProperty("replaced").GetInt32(),
                Renamed = Strings(root, "renamed"),
                Kept = Strings(root, "kept"),
                Skipped = Strings(root, "skipped")
            };
        }

        private static List<string> Strings(JsonElement root, string name)
        {
            return root.TryGetProperty(name, out var values)
                ? [.. values.EnumerateArray().Select(s => s.GetString())]
                : [];
        }
    }
}
