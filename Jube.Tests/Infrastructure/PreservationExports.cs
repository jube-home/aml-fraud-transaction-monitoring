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
using System.Text.Json;
using System.Threading.Tasks;
using Jube.Service.Query.PreservationOperation;
using Jube.Service.Reactivity;
using Jube.Service.Repository.Preservation;
using Jube.Test.Security.PenTest;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using Fixture = Jube.Test.Infrastructure.DatabaseFixture.DatabaseFixture;

namespace Jube.Test.Infrastructure
{
    internal static class PreservationExports
    {
        public const string Operations = "/api/PreservationOperation";
        public const string Packages = "/api/PreservationPackage";

        private static readonly JsonSerializerOptions web = new(JsonSerializerDefaults.Web);

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        public static Task<PenTestResponse> StartAsync(PenTestClient client, string? password, object export)
        {
            var body = JsonSerializer.SerializeToUtf8Bytes(
                new { preservationOperationKindId = 3, password, export }, web);

            return client.SendAsync("POST", Operations, body, "application/json");
        }

        public static async Task<byte[]> ExportAsync(PenTestClient client, Fixture fx, string serverSecret,
            string password, object export)
        {
            var start = await StartAsync(client, password, export);

            Assert.True(start.Status == 202, $"export start failed: {start.Status} {start.Snippet()}");

            var guid = ReadGuid(start.Body, "guid")!.Value;
            int id;

            await using (var db = fx.GetDbContext())
            {
                id = await db.PreservationOperation.Where(w => w.Guid == guid).Select(s => s.Id).FirstAsync();
            }

            await new PreservationOperationJob(fx.ConnectionString, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), PreservationLimits.Default, serverSecret).RunAsync(id, "pentest");

            var operation = await client.GetAsync($"{Operations}/{guid}");
            var packageGuid = ReadGuid(operation.Body, "packageGuid");

            Assert.True(packageGuid is not null,
                $"export did not finish: {operation.Status} {operation.Snippet()}");

            var package = await client.GetAsync($"{Packages}/{packageGuid}");
            Assert.True(package.IsSuccess, $"package read failed: {package.Status} {package.Snippet()}");

            using var document = JsonDocument.Parse(package.Body);
            var chunkCount = document.RootElement.GetProperty("chunkCount").GetInt32();
            var pieces = new List<byte[]>();

            for (var sequence = 0; sequence < chunkCount; sequence++)
            {
                var chunk = await client.GetAsync($"{Packages}/{packageGuid}/Chunk/{sequence}");
                Assert.True(chunk.IsSuccess, $"piece {sequence} failed: {chunk.Status} {chunk.Snippet()}");

                using var piece = JsonDocument.Parse(chunk.Body);
                pieces.Add(piece.RootElement.GetProperty("content").GetBytesFromBase64());
            }

            await client.SendAsync("DELETE", $"{Packages}/{packageGuid}");

            return [.. pieces.SelectMany(s => s)];
        }

        private static Guid? ReadGuid(string json, string name)
        {
            using var document = JsonDocument.Parse(json);

            return document.RootElement.ValueKind == JsonValueKind.Object
                   && document.RootElement.TryGetProperty(name, out var value)
                   && value.ValueKind == JsonValueKind.String
                ? value.GetGuid()
                : null;
        }
    }
}
