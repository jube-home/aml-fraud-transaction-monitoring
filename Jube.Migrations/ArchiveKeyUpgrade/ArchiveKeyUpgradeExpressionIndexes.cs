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
using System.Linq;
using System.Threading.Tasks;
using Npgsql;
using NpgsqlTypes;

namespace Jube.Migrations.ArchiveKeyUpgrade
{
    public sealed class ArchiveKeyUpgradeExpressionIndexes(ArchiveKeyUpgradeSession session)
    {
        private const string PayloadPattern = "->\\s*'payload'(?:::text)?\\)?\\s*->>\\s*'([^']+)'";

        private const string PhysicalSql = """
                                           SELECT g.m[1]
                                           FROM pg_index i
                                                    JOIN pg_class c ON c.oid = i.indexrelid
                                                    JOIN pg_am a ON a.oid = c.relam
                                                    CROSS JOIN LATERAL regexp_matches(pg_get_indexdef(i.indexrelid), @pattern, 'g') AS g(m)
                                           WHERE i.indrelid = '"Archive"'::regclass
                                             AND NOT i.indisprimary AND NOT i.indisunique AND a.amname = 'btree'
                                           """;

        private const string RequestXPathSql = """
                                               SELECT x."Id"
                                               FROM "EntityAnalysisModelRequestXpath" x
                                               WHERE x."Name" IS NOT NULL AND replace(x."Name", ' ', '_') = replace(@key, ' ', '_')
                                                 AND x."Active" = 1 AND coalesce(x."Deleted", 0) = 0 AND x."EntityAnalysisModelId" IS NOT NULL
                                                 AND x."Guid" IS NOT NULL
                                               """;

        private const string InlineFunctionSql = """
                                                 SELECT x."Id"
                                                 FROM "EntityAnalysisModelInlineFunction" x
                                                 WHERE x."Name" IS NOT NULL AND replace(x."Name", ' ', '_') = replace(@key, ' ', '_')
                                                   AND x."Active" = 1 AND coalesce(x."Deleted", 0) = 0 AND x."EntityAnalysisModelId" IS NOT NULL
                                                   AND x."Guid" IS NOT NULL
                                                 """;

        public async Task FlagAsync()
        {
            var indexed = await session.QueryAsync(PhysicalSql, r => r.GetString(0),
                new NpgsqlParameter("pattern", PayloadPattern)).ConfigureAwait(false);

            foreach (var key in indexed.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
            {
                session.Token.ThrowIfCancellationRequested();

                if (!await FlagKeyAsync(key).ConfigureAwait(false))
                {
                    session.Log(
                        $"no request XPath or inline function is named {key}, so it is not flagged Archive Key.");
                }
            }
        }

        private async Task<bool> FlagKeyAsync(string key)
        {
            var requestXPaths = await session
                .QueryAsync(RequestXPathSql, r => r.GetInt32(0), new NpgsqlParameter("key", key))
                .ConfigureAwait(false);

            if (requestXPaths.Count > 0)
            {
                await FlagAsync("EntityAnalysisModelRequestXpath", "EntityAnalysisModelRequestXpathVersion",
                    "EntityAnalysisModelRequestXpathId", [.. requestXPaths], key).ConfigureAwait(false);

                return true;
            }

            var inlineFunctions = await session
                .QueryAsync(InlineFunctionSql, r => r.GetInt32(0), new NpgsqlParameter("key", key))
                .ConfigureAwait(false);

            if (inlineFunctions.Count == 0)
            {
                return false;
            }

            await FlagAsync("EntityAnalysisModelInlineFunction", "EntityAnalysisModelInlineFunctionVersion",
                "EntityAnalysisModelInlineFunctionId", [.. inlineFunctions], key).ConfigureAwait(false);

            return true;
        }

        private async Task FlagAsync(string table, string versionTable, string parentColumn, int[] ids, string key)
        {
            // ReSharper disable once BitwiseOperatorOnEnumWithoutFlags
            var parameter = new NpgsqlParameter("ids", NpgsqlDbType.Array | NpgsqlDbType.Integer) { Value = ids };

            var live = await session.ExecuteAsync(
                $"UPDATE \"{table}\" SET \"ReportTable\" = 1 WHERE \"Id\" = ANY(@ids) AND \"ReportTable\" IS DISTINCT FROM 1",
                parameter).ConfigureAwait(false);

            var versions = await session.ExecuteAsync(
                    $"UPDATE \"{versionTable}\" SET \"ReportTable\" = 1 WHERE \"{parentColumn}\" = ANY(@ids) AND \"ReportTable\" IS DISTINCT FROM 1",
                    // ReSharper disable once BitwiseOperatorOnEnumWithoutFlags
                    new NpgsqlParameter("ids", NpgsqlDbType.Array | NpgsqlDbType.Integer) { Value = ids })
                .ConfigureAwait(false);

            if (live + versions > 0)
            {
                session.Log(
                    $"{key} is now flagged Archive Key on {live} {table} rows and {versions} version rows, as it has an index on Archive.");
            }
        }
    }
}