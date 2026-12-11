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
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Engine.EntityAnalysisModelManager.Helpers;
using Jube.Engine.Sanctions;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Microsoft.VisualBasic.FileIO;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RekeySanctionEntryHashToSha256Tests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly (string Reference, string Name)[] rows =
        [
            ("36", "AEROCARIBBEAN AIRLINES"),
            ("173", "ANGLO-CARIBBEAN CO., LTD."),
            ("R-9", "Żółć Ñandú"),
            ("D-1", "RETIRED PARTY")
        ];

        private int sourceId;

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            sourceId = await dbContext.InsertWithInt32IdentityAsync(new SanctionEntrySource
            {
                Name = $"{DatabaseFixture.Prefix}Rekey{Guid.NewGuid():N}"[..40],
                Severity = 2,
                Delimiter = ',',
                MultiPartStringIndex = "1",
                ReferenceIndex = 0,
                EnableDirectoryLocation = 0,
                EnableHttpLocation = 0,
                DirectoryLocation = "/tmp/does-not-matter",
                Skip = 0
            });

            foreach (var (reference, name) in rows)
            {
                await dbContext.InsertWithInt32IdentityAsync(new SanctionEntry
                {
                    SanctionEntryElementValue = name,
                    SanctionEntryReference = reference,
                    SanctionEntrySourceId = sourceId,
                    SanctionEntryHash = LegacyMd5(sourceId + name + reference),
                    SanctionPayload = $"{reference},{name}",
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix,
                    Deleted = reference == "D-1" ? (byte)1 : (byte)0
                });
            }
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.SanctionEntry.Where(w => w.SanctionEntrySourceId == sourceId).DeleteAsync();
            await dbContext.SanctionEntrySource.Where(w => w.Id == sourceId).DeleteAsync();
        }

        private static string LegacyMd5(string input)
        {
            return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(input)));
        }

        private static TextFieldParser Parser()
        {
            var csv = string.Join("\n", rows.Select(row => $"{row.Reference},\"{row.Name}\"")) + "\n";

            return new TextFieldParser(new StringReader(csv))
            {
                TextFieldType = FieldType.Delimited,
                Delimiters = [","]
            };
        }

        [Fact]
        public async Task EveryRowIsRekeyedToTheHashTheImporterNowComputesAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.ExecuteAsync(SanctionData.RekeySql);

            var stored = await dbContext.SanctionEntry.Where(w => w.SanctionEntrySourceId == sourceId)
                .ToListAsync();

            stored.Should().HaveCount(rows.Length);

            foreach (var entry in stored)
            {
                entry.SanctionEntryHash.Should().Be(HashHelper.GetHash(
                    sourceId + entry.SanctionEntryElementValue + entry.SanctionEntryReference));

                entry.SanctionEntryHash.Should().HaveLength(64);
            }
        }

        [Fact]
        public async Task RekeyingTwiceChangesNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.ExecuteAsync(SanctionData.RekeySql);

            var once = await dbContext.SanctionEntry.Where(w => w.SanctionEntrySourceId == sourceId)
                .ToDictionaryAsync(k => k.Id, v => v.SanctionEntryHash);

            await dbContext.ExecuteAsync(SanctionData.RekeySql);

            var twice = await dbContext.SanctionEntry.Where(w => w.SanctionEntrySourceId == sourceId)
                .ToDictionaryAsync(k => k.Id, v => v.SanctionEntryHash);

            twice.Should().Equal(once);
        }

        [Fact]
        public async Task AnImportStraightAfterTheRekeyInsertsNothingAndRetiresNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.ExecuteAsync(SanctionData.RekeySql);

            var repository = new SanctionEntryRepository(dbContext);
            var outcomes = new List<SanctionEntryUpsertOutcome>();

            using var parser = Parser();

            var result = await SanctionEntryFileImporter.ImportAsync(parser, sourceId, "1", 0, 0,
                async (record, token) =>
                {
                    var (_, outcome) = await repository.UpsertAsync(new SanctionEntry
                    {
                        SanctionEntryElementValue = record.ElementValue,
                        SanctionEntrySourceId = sourceId,
                        SanctionPayload = record.Payload,
                        SanctionEntryReference = record.Reference,
                        SanctionEntryHash = record.Hash,
                        CreatedDate = DateTime.UtcNow,
                        CreatedUser = DatabaseFixture.Prefix
                    }, token: token);

                    outcomes.Add(outcome);
                },
                (_, _) => Task.CompletedTask, TestLog.NoOp);

            var removed = await SanctionEntryFileImporter.ReconcileRemovedAsync(repository, sourceId,
                result.Hashes, DatabaseFixture.Prefix, TestLog.NoOp);

            var total = await dbContext.SanctionEntry.CountAsync(w => w.SanctionEntrySourceId == sourceId);

            outcomes.Should().HaveCount(rows.Length);
            outcomes.Should().NotContain(SanctionEntryUpsertOutcome.Inserted);
            outcomes.Count(outcome => outcome == SanctionEntryUpsertOutcome.Revived).Should().Be(1,
                "the retired entry that is back in the file is matched and revived, not inserted again");
            removed.Should().BeEmpty();
            total.Should().Be(rows.Length);
        }
    }
}
