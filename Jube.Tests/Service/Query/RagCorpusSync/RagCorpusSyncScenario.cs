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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Service.Query.RagCorpusSync;
using Jube.Service.Query.RagCorpusSync.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Npgsql;

namespace Jube.Test.Service.Query.RagCorpusSync
{
    internal sealed partial class RagCorpusSyncScenario : IAsyncDisposable
    {
        private readonly DatabaseFixture fx;

        private RagCorpusSyncScenario(DatabaseFixture fx)
        {
            this.fx = fx;
            Schema = "ragsync_" + Guid.NewGuid().ToString("N")[..10];
        }

        public string Schema { get; }

        public string ConnectionString =>
            fx.ConnectionString.TrimEnd(';') + $";Search Path={Schema},jube,public;Pooling=false";

        public string ApplicationConnectionString =>
            fx.ApplicationConnectionString.TrimEnd(';') + $";Search Path={Schema},jube,public;Pooling=false";

        public TestLog Log { get; } = new();

        public System.Collections.Concurrent.ConcurrentQueue<string> Console { get; } = new();

        public string ConsoleText => string.Join('\n', Console);

        public static async Task<RagCorpusSyncScenario> CreateAsync(DatabaseFixture fx)
        {
            var scenario = new RagCorpusSyncScenario(fx);

            await scenario.NonQueryAsync($"""
                                          CREATE SCHEMA "{scenario.Schema}";
                                          CREATE TABLE "{scenario.Schema}"."AskJoobyRagChunk" (LIKE "AskJoobyRagChunk" INCLUDING ALL);
                                          CREATE TABLE "{scenario.Schema}"."RagHash" (LIKE "RagHash" INCLUDING ALL);
                                          """);

            if (!fx.RunsAsRestrictedApplicationRole)
            {
                return scenario;
            }

            var match = RoleName().Match(fx.ApplicationConnectionString);
            var role = match.Success
                ? match.Groups[1].Value
                : new NpgsqlConnectionStringBuilder(fx.ApplicationConnectionString).Username;

            await scenario.NonQueryAsync($"""
                                          GRANT USAGE ON SCHEMA "{scenario.Schema}" TO "{role}";
                                          GRANT SELECT, INSERT, UPDATE ON ALL TABLES IN SCHEMA "{scenario.Schema}" TO "{role}";
                                          GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA "{scenario.Schema}" TO "{role}";
                                          """);

            return scenario;
        }

        public RagCorpusSyncJob Job(SyntheticRagCorpus? corpus, RagCorpusSyncOptions? options = null,
            string host = "test-host", Action<RagCorpusSyncProgress>? progress = null, bool restricted = false,
            string? directory = null)
        {
            return new RagCorpusSyncJob(restricted ? ApplicationConnectionString : ConnectionString, Log,
                options ?? Fast(), directory ?? corpus!.Directory, host, progress, Console.Enqueue);
        }

        public static RagCorpusSyncOptions Fast(int batchSize = 500, double ratio = 0.5, bool force = false,
            int progressSeconds = 0)
        {
            return new RagCorpusSyncOptions(batchSize, 0, 60, ratio, force, progressSeconds);
        }

        public DbContext Context()
        {
            return DataConnectionDbContext.GetResilientDbContextDataConnection(ConnectionString, Log);
        }

        public async Task<Dictionary<string, RagChunkRow>> ChunksAsync()
        {
            var rows = new Dictionary<string, RagChunkRow>(StringComparer.Ordinal);

            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand($"""
                                                         SELECT "Hash", "ParentHash", "SourceFile", "StartLine", "EndLine", "Deleted", "DeletedUser",
                                                                "Embedding"::text, xmin::text::bigint, "QualifiedName", "RoutingDomainId", "SourceRoute",
                                                                "SourceHash", "RagHashId"
                                                         FROM "{Schema}"."AskJoobyRagChunk"
                                                         """, connection);

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                rows[reader.GetString(0)] = new RagChunkRow(reader.GetString(0),
                    await reader.IsDBNullAsync(1) ? null : reader.GetString(1),
                    await reader.IsDBNullAsync(2) ? null : reader.GetString(2),
                    await reader.IsDBNullAsync(3) ? null : reader.GetInt32(3),
                    await reader.IsDBNullAsync(4) ? null : reader.GetInt32(4),
                    reader.GetInt16(5),
                    await reader.IsDBNullAsync(6) ? null : reader.GetString(6),
                    await reader.IsDBNullAsync(7) ? null : reader.GetString(7),
                    reader.GetInt64(8),
                    await reader.IsDBNullAsync(9) ? null : reader.GetString(9),
                    await reader.IsDBNullAsync(10) ? null : reader.GetInt16(10),
                    await reader.IsDBNullAsync(11) ? null : reader.GetString(11),
                    await reader.IsDBNullAsync(12) ? null : reader.GetString(12),
                    await reader.IsDBNullAsync(13) ? null : reader.GetInt32(13));
            }

            return rows;
        }

        public async Task<List<RagHash>> RunsAsync()
        {
            await using var dbContext = Context();

            return [.. dbContext.RagHash.OrderBy(o => o.Id)];
        }

        public Task<long> RunXminAsync(int id)
        {
            return ScalarAsync<long>($"""SELECT xmin::text::bigint FROM "{Schema}"."RagHash" WHERE "Id" = {id}""");
        }

        public async Task SeedAsync(string hash, string content, string? parent, string source, int start, int end,
            float[]? vector, short deleted = 0, string? qualifiedName = null, byte? routingDomainId = null,
            string? sourceRoute = null, string? sourceHash = null)
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand($"""
                                                         INSERT INTO "{Schema}"."AskJoobyRagChunk"
                                                             ("Hash", "ParentHash", "CategoryId", "KindId", "SourceFile", "StartLine", "EndLine", "QualifiedName",
                                                              "Content", "Embedding", "CreatedDate", "Deleted", "RoutingDomainId", "SourceRoute", "SourceHash")
                                                         VALUES (@hash, @parent, 1, 3, @source, @start, @end, @name, @content, @embedding::halfvec,
                                                                 now() at time zone 'utc', @deleted, @domain, @route, @sourceHash)
                                                         """, connection);

            command.Parameters.AddWithValue("hash", hash);
            command.Parameters.AddWithValue("parent", (object?)parent ?? DBNull.Value);
            command.Parameters.AddWithValue("source", source);
            command.Parameters.AddWithValue("start", start);
            command.Parameters.AddWithValue("end", end);
            command.Parameters.AddWithValue("name", (object?)qualifiedName ?? source);
            command.Parameters.AddWithValue("content", content);
            command.Parameters.AddWithValue("embedding",
                vector is null ? DBNull.Value : Jube.Rag.Reading.RagCorpusReader.VectorText(vector));
            command.Parameters.AddWithValue("deleted", deleted);
            command.Parameters.AddWithValue("domain", routingDomainId is null ? DBNull.Value : (short)routingDomainId);
            command.Parameters.AddWithValue("route", (object?)sourceRoute ?? DBNull.Value);
            command.Parameters.AddWithValue("sourceHash", (object?)sourceHash ?? DBNull.Value);

            await command.ExecuteNonQueryAsync();
        }

        public async Task SeedFromCorpusAsync(SyntheticRagCorpus corpus, Func<SyntheticRagChunk, bool>? include = null)
        {
            foreach (var chunk in corpus.Chunks.Where(c => include?.Invoke(c) ?? true))
            {
                await SeedChunkAsync(corpus, chunk);
            }
        }

        public Task SeedChunkAsync(SyntheticRagCorpus corpus, SyntheticRagChunk chunk)
        {
            return SeedAsync(chunk.Hash, chunk.Content, chunk.Parent, chunk.Source, chunk.Start, chunk.End,
                chunk.State == Jube.Rag.Building.Models.RagEmbeddingState.Embedded ? chunk.Vector : null,
                routingDomainId: chunk.RoutingDomainId, sourceRoute: chunk.SourceRoute,
                sourceHash: corpus.SourceHashOf(chunk.Source));
        }

        public async Task<int> NonQueryAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand(sql, connection);
            command.CommandTimeout = 1800;

            return await command.ExecuteNonQueryAsync();
        }

        public async Task<T> ScalarAsync<T>(string sql)
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand(sql, connection);

            return (T)Convert.ChangeType((await command.ExecuteScalarAsync())!, typeof(T));
        }

        public async ValueTask DisposeAsync()
        {
            await NonQueryAsync($"""DROP SCHEMA IF EXISTS "{Schema}" CASCADE""");
        }

        [System.Text.RegularExpressions.GeneratedRegex(@"role=(\w+)")]
        private static partial System.Text.RegularExpressions.Regex RoleName();
    }
}