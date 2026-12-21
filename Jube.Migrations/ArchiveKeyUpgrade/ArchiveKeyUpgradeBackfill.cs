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
using System.Threading.Tasks;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Data.Query.GetArchiveKeyFieldsByEntityAnalysisModelIdQuery;
using Jube.Data.Query.GetArchiveKeyReindexBoundaryQuery;
using Jube.Data.Query.GetArchiveKeyReindexSampleQuery;
using Jube.Data.Query.UpsertArchiveKeyReindexBatchQuery;
using Jube.Dto.Options;
using Npgsql;
using NpgsqlTypes;

namespace Jube.Migrations.ArchiveKeyUpgrade
{
    public sealed class ArchiveKeyUpgradeBackfill(ArchiveKeyUpgradeSession session)
    {
        public const string RequestedUser = "Administrator";
        public const string ClaimedBy = "ArchiveKeyUpgrade";
        public const int SampleSize = 500;
        public const int FullSampleBelowRows = 1_000_000;
        public const double SampleRows = 20_000;

        private const string ModelsSql = """
                                         SELECT "Id", "TenantRegistryId" FROM "EntityAnalysisModel"
                                         WHERE "Active" = 1 AND coalesce("Deleted", 0) = 0 ORDER BY "Id"
                                         """;

        private const string SeedSql = """
                                       INSERT INTO "ArchiveKeyReindex" ("Guid", "TenantRegistryId", "EntityAnalysisModelId", "SourceKindId",
                                                                               "SourceGuid", "Key", "ProcessingTypeId", "ValueColumnId", "DataTypeId",
                                                                               "ExtractionId", "JsonPath", "StatusId", "RequestKindId", "RequestedDate",
                                                                               "RequestedUser", "StartedDate", "HeartbeatDate", "ClaimedBy", "RunCount",
                                                                               "HighWaterMarkId", "LastArchiveId")
                                       VALUES (@guid, @tenant, @model, @kind, @source, @key, @type, @column, @dataType, @extraction, @path,
                                               @running, @upgrade, @now, @user, @now, @now, @claimedBy, 1, @highWaterMark, 0)
                                       ON CONFLICT ("EntityAnalysisModelId", "SourceKindId", "SourceGuid") WHERE "Deleted" = 0 DO NOTHING
                                       """;

        private const string RunningSql = """
                                          SELECT "Id", "EntityAnalysisModelId", "HighWaterMarkId", "LastArchiveId"
                                          FROM "ArchiveKeyReindex"
                                          WHERE "StatusId" = @running AND "Deleted" = 0
                                          ORDER BY "Id"
                                          """;

        private const string FinishSql = """
                                         UPDATE "ArchiveKeyReindex"
                                         SET "LastArchiveId" = "HighWaterMarkId", "HeartbeatDate" = @now
                                         WHERE "StatusId" = @running AND "Deleted" = 0 AND "LastArchiveId" < "HighWaterMarkId"
                                         """;

        private const string CompleteSql = """
                                           UPDATE "ArchiveKeyReindex"
                                           SET "StatusId" = @indexed, "SampleCompared" = @compared, "SampleMismatched" = @mismatched,
                                               "CompletedDate" = @now, "HeartbeatDate" = @now, "ErrorCode" = NULL
                                           WHERE "Id" = @id
                                           """;

        public async Task SeedAsync()
        {
            var highWaterMark = await session.ScalarAsync<long?>("SELECT max(\"Id\") FROM \"Archive\"")
                .ConfigureAwait(false) ?? 0;

            var models = await session.QueryAsync(ModelsSql,
                    r => (Id: r.GetInt32(0), Tenant: r.IsDBNull(1) ? (int?)null : r.GetInt32(1)))
                .ConfigureAwait(false);

            var seeded = 0;

            foreach (var model in models.Where(w => w.Tenant.HasValue))
            {
                session.Token.ThrowIfCancellationRequested();

                var fields = await new GetArchiveKeyFieldsByEntityAnalysisModelIdQuery(session.DbContext)
                    .ExecuteAsync(model.Id, session.Token).ConfigureAwait(false);

                foreach (var (kind, guid, name, dataTypeId, column, _, _, extraction, _, _) in fields.Where(w =>
                             w.IsArchiveKey && !w.IsEntryKey))
                {
                    var descriptor = ArchiveKeyKindDescriptor.For(kind);

                    seeded += await session.ExecuteAsync(SeedSql,
                        new NpgsqlParameter("guid", Guid.NewGuid()),
                        new NpgsqlParameter("tenant", model.Tenant!.Value),
                        new NpgsqlParameter("model", model.Id),
                        new NpgsqlParameter("kind", (short)kind),
                        new NpgsqlParameter("source", guid),
                        new NpgsqlParameter("key", name),
                        new NpgsqlParameter("type", (short)descriptor.ProcessingType),
                        new NpgsqlParameter("column", (short)column),
                        new NpgsqlParameter("dataType", (short)dataTypeId),
                        new NpgsqlParameter("extraction", (short)extraction),
                        // ReSharper disable once BitwiseOperatorOnEnumWithoutFlags
                        new NpgsqlParameter("path", NpgsqlDbType.Array | NpgsqlDbType.Text)
                            { Value = descriptor.PathSegments(name).ToArray() },
                        new NpgsqlParameter("running", (short)ArchiveKeyReindexStatus.Running),
                        new NpgsqlParameter("upgrade", (short)ArchiveKeyReindexRequestKind.Upgrade),
                        new NpgsqlParameter("now", NpgsqlDbType.Timestamp) { Value = DateTime.UtcNow },
                        new NpgsqlParameter("user", RequestedUser),
                        new NpgsqlParameter("claimedBy", ClaimedBy),
                        new NpgsqlParameter("highWaterMark", highWaterMark)).ConfigureAwait(false);
                }
            }

            session.Log(
                $"{seeded} Archive Key fields are queued for their history, up to Archive identity {highWaterMark}.");
        }

        public async Task WalkAsync()
        {
            var running = await RunningAsync().ConfigureAwait(false);

            if (running.Count == 0)
            {
                session.Log("no Archive Key field has history left to write.");

                return;
            }

            var highWaterMark = running.Max(m => m.HighWaterMark);
            var lo = running.Min(m => m.LastArchiveId);
            var models = running.Select(s => s.ModelId).Distinct().ToArray();

            if (highWaterMark > lo)
            {
                await RequirePostgres16Async().ConfigureAwait(false);
            }

            session.Log(
                $"walking Archive from identity {lo} to {highWaterMark} for {running.Count} fields, {session.BatchSize} records a batch.");

            var boundary = new GetArchiveKeyReindexBoundaryQuery(session.DbContext);
            var upsert = new UpsertArchiveKeyReindexBatchQuery(session.DbContext);
            var batches = 0;

            while (lo < highWaterMark)
            {
                session.Token.ThrowIfCancellationRequested();

                var hi = await boundary.ExecuteAsync(lo, highWaterMark, models, session.BatchSize, session.Token)
                    .ConfigureAwait(false);

                if (hi is null)
                {
                    break;
                }

                await upsert.ExecuteAsync(lo, hi.Value, DateTime.UtcNow, session.Token).ConfigureAwait(false);

                lo = hi.Value;
                batches++;
                session.WalkBatchCommitted?.Invoke(batches);

                session.Progress(
                    $"walked Archive to identity {lo} of {highWaterMark} ({100.0 * lo / Math.Max(1, highWaterMark):F1}%).");
            }

            await session.ExecuteAsync(FinishSql,
                new NpgsqlParameter("now", NpgsqlDbType.Timestamp) { Value = DateTime.UtcNow },
                new NpgsqlParameter("running", (short)ArchiveKeyReindexStatus.Running)).ConfigureAwait(false);

            session.Log($"the walk of Archive is complete after {batches} batches.");
        }

        public async Task SampleAsync()
        {
            var running = await RunningAsync().ConfigureAwait(false);

            if (running.Count == 0)
            {
                return;
            }

            var rows = await session.ScalarAsync<double?>(
                               "SELECT reltuples::float8 FROM pg_class WHERE oid = '\"Archive\"'::regclass")
                           .ConfigureAwait(false) ??
                       0;

            var percent = rows < FullSampleBelowRows ? 100d : Math.Clamp(100d * SampleRows / rows, 1d, 100d);
            var query = new GetArchiveKeyReindexSampleQuery(session.DbContext);

            foreach (var row in running)
            {
                session.Token.ThrowIfCancellationRequested();

                var sample = await query.ExecuteAsync(row.Id, percent, SampleSize, session.Token).ConfigureAwait(false);

                await session.ExecuteAsync(CompleteSql,
                    new NpgsqlParameter("indexed", (short)ArchiveKeyReindexStatus.Indexed),
                    new NpgsqlParameter("compared", sample.Compared),
                    new NpgsqlParameter("mismatched", sample.Mismatched),
                    new NpgsqlParameter("now", NpgsqlDbType.Timestamp) { Value = DateTime.UtcNow },
                    new NpgsqlParameter("id", row.Id)).ConfigureAwait(false);

                if (sample.Mismatched > 0)
                {
                    session.Log(
                        $"field {row.Id}: {sample.Mismatched} of {sample.Compared} sampled keys disagree with the archived JSON.");
                }
            }

            session.Log($"{running.Count} Archive Key fields are indexed and sampled.");
        }

        private Task<List<(long Id, int ModelId, long HighWaterMark, long LastArchiveId)>> RunningAsync()
        {
            return session.QueryAsync(RunningSql,
                r => (r.GetInt64(0), r.GetInt32(1), r.GetInt64(2), r.GetInt64(3)),
                new NpgsqlParameter("running", (short)ArchiveKeyReindexStatus.Running));
        }

        private async Task RequirePostgres16Async()
        {
            var version = await session.ScalarAsync<int>("SELECT current_setting('server_version_num')::integer")
                .ConfigureAwait(false);

            if (version < 160000)
            {
                throw new InvalidOperationException(
                    "The Archive Key upgrade needs PostgreSQL 16 or later (it casts archived values with pg_input_is_valid). " +
                    "Upgrade PostgreSQL and start the application again.");
            }
        }
    }
}