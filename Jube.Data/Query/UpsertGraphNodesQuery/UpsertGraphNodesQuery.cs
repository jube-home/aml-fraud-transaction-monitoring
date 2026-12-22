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

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.UpsertGraphNodesQuery
{
    public class UpsertGraphNodesQuery(DbContext dbContext, int tenantRegistryId)
    {
        private const string UpsertSql = """
                                         WITH incoming AS (
                                             SELECT k."Key", k."Value", k."FirstSeen", k."LastSeen"
                                             FROM unnest(@keys::text[], @values::text[], @firsts::timestamp[], @lasts::timestamp[])
                                                 AS k("Key", "Value", "FirstSeen", "LastSeen")
                                         ), upserted AS (
                                             INSERT INTO "GraphNode" ("TenantRegistryId", "Key", "Value", "FirstSeen", "LastSeen")
                                             SELECT @tenant, i."Key", i."Value", i."FirstSeen", i."LastSeen" FROM incoming i
                                             ON CONFLICT ("TenantRegistryId", "Key", "Value") DO UPDATE SET
                                                 "FirstSeen" = LEAST("GraphNode"."FirstSeen", EXCLUDED."FirstSeen"),
                                                 "LastSeen" = GREATEST("GraphNode"."LastSeen", EXCLUDED."LastSeen")
                                             RETURNING "Id", "Key", "Value"
                                         )
                                         SELECT "Id", "Key", "Value" FROM upserted
                                         """;

        public async Task<Dictionary<(string Key, string Value), long>> ExecuteAsync(
            IReadOnlyList<GraphNodeTouch> touches, CancellationToken token = default)
        {
            var result = new Dictionary<(string Key, string Value), long>();

            if (touches.Count == 0)
            {
                return result;
            }

            var rows = await dbContext.QueryToListAsync<GraphNodeKeyRow>(UpsertSql, token,
                    new DataParameter("tenant", tenantRegistryId, DataType.Int32),
                    new DataParameter("keys", touches.Select(t => t.Key).ToArray()),
                    new DataParameter("values", touches.Select(t => t.Value).ToArray()),
                    new DataParameter("firsts", touches.Select(t => t.FirstSeen).ToArray()),
                    new DataParameter("lasts", touches.Select(t => t.LastSeen).ToArray()))
                .ConfigureAwait(false);

            foreach (var row in rows)
            {
                result[(row.Key, row.Value)] = row.Id;
            }

            return result;
        }
    }
}