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
using Jube.Dto.Options;
using Npgsql;

namespace Jube.Migrations.ArchiveKeyUpgrade
{
    public sealed class ArchiveKeyUpgradeIdentity(ArchiveKeyUpgradeSession session)
    {
        public const string UniqueIndexName = "IX_ArchiveKey_Entry_Kind_Key";
        public const string DedupeUser = "ArchiveKeyDedupe";

        public static readonly string[] Statements = [UniqueIndexSql];

        private const string UniqueIndexSql = """
                                              CREATE UNIQUE INDEX CONCURRENTLY IF NOT EXISTS "IX_ArchiveKey_Entry_Kind_Key"
                                                  ON "ArchiveKey" ("EntityAnalysisModelInstanceEntryGuid", "ProcessingTypeId", "Key")
                                                  WHERE "Deleted" = 0
                                              """;

        private const string ReindexSql = "REINDEX INDEX CONCURRENTLY \"" + UniqueIndexName + "\"";

        private const string DedupeSql = """
                                         UPDATE "ArchiveKey" k
                                         SET "Deleted" = 1, "DeletedDate" = now() AT TIME ZONE 'UTC', "DeletedUser" = @user
                                         WHERE k."Id" > @lo AND k."Id" <= @hi AND k."Deleted" = 0
                                           AND EXISTS (SELECT 1 FROM "ArchiveKey" o
                                                       WHERE o."EntityAnalysisModelInstanceEntryGuid" = k."EntityAnalysisModelInstanceEntryGuid"
                                                         AND o."ProcessingTypeId" = k."ProcessingTypeId" AND o."Key" = k."Key"
                                                         AND o."Deleted" = 0 AND o."Id" < k."Id")
                                         """;

        private const string IndexStateSql = """
                                             SELECT i.indisvalid
                                             FROM pg_index i JOIN pg_class c ON c.oid = i.indexrelid
                                             WHERE c.relname = @name AND c.relnamespace = current_schema()::regnamespace
                                             """;

        public async Task RunAsync()
        {
            await RetypeTtlCountersAsync("ArchiveKey").ConfigureAwait(false);
            await RetypeTtlCountersAsync("ArchiveKeyVersion").ConfigureAwait(false);
            await DedupeAsync().ConfigureAwait(false);
            await BuildUniqueIndexAsync().ConfigureAwait(false);
        }

        private async Task RetypeTtlCountersAsync(string table)
        {
            var sql = $"UPDATE \"{table}\" SET \"ProcessingTypeId\" = @new WHERE \"Id\" > @lo AND \"Id\" <= @hi " +
                      "AND \"ProcessingTypeId\" = @old AND \"KeyValueLong\" IS NOT NULL";

            var retyped = await ForEachIdRangeAsync(table, sql, $"retyping TTL counter keys in {table}",
                new NpgsqlParameter("new", (short)ArchiveKeyProcessingType.TtlCounter),
                new NpgsqlParameter("old", (short)ArchiveKeyProcessingType.AbstractionRule)).ConfigureAwait(false);

            session.Log($"{retyped} TTL counter rows in {table} are on their own processing type.");
        }

        private async Task DedupeAsync()
        {
            var deleted = await ForEachIdRangeAsync("ArchiveKey", DedupeSql, "logically deleting duplicate keys",
                new NpgsqlParameter("user", DedupeUser)).ConfigureAwait(false);

            session.Log($"{deleted} duplicate live keys were logically deleted, the lowest identity kept.");
        }

        private async Task BuildUniqueIndexAsync()
        {
            for (var attempt = 1; attempt <= 2; attempt++)
            {
                var valid = await IsValidAsync(UniqueIndexName).ConfigureAwait(false);

                try
                {
                    await session.ExecuteAsync(valid == false ? ReindexSql : UniqueIndexSql).ConfigureAwait(false);
                }
                catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
                {
                    session.Log($"building {UniqueIndexName} met duplicate keys (attempt {attempt}).");
                }

                if (await IsValidAsync(UniqueIndexName).ConfigureAwait(false) == true)
                {
                    break;
                }

                if (attempt != 1)
                {
                    throw new InvalidOperationException(
                        $"The unique index {UniqueIndexName} on ArchiveKey could not be built because live rows " +
                        "still share an entry, processing type and key after two clean-ups, which means another " +
                        "node is still writing duplicate Archive Keys. Stop every other node and start the " +
                        "application again: the upgrade resumes where it stopped.");
                }

                await DedupeAsync().ConfigureAwait(false);
            }

            session.Log($"{UniqueIndexName} is valid.");
        }

        private Task<bool?> IsValidAsync(string name)
        {
            return session.ScalarAsync<bool?>(IndexStateSql, new NpgsqlParameter("name", name));
        }

        private async Task<long> ForEachIdRangeAsync(string table, string sql, string activity,
            params NpgsqlParameter[] parameters)
        {
            var bounds = await session.QueryAsync(
                    $"SELECT min(\"Id\"), max(\"Id\") FROM \"{table}\"",
                    r => (Min: r.IsDBNull(0) ? (long?)null : r.GetInt64(0),
                        Max: r.IsDBNull(1) ? (long?)null : r.GetInt64(1)))
                .ConfigureAwait(false);

            var (min, max) = bounds[0];

            if (min is null || max is null)
            {
                return 0;
            }

            var total = 0L;

            for (var lo = min.Value - 1; lo < max.Value; lo += session.ScanSpan)
            {
                session.Token.ThrowIfCancellationRequested();

                var hi = Math.Min(lo + session.ScanSpan, max.Value);

                NpgsqlParameter[] range =
                [
                    .. parameters.Select(p => new NpgsqlParameter(p.ParameterName, p.Value)),
                    new("lo", lo),
                    new("hi", hi)
                ];

                total += await session.ExecuteAsync(sql, range).ConfigureAwait(false);

                session.Progress($"{activity}: through {table} identity {hi} of {max.Value}.");
            }

            return total;
        }
    }
}