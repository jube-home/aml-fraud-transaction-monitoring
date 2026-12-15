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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Migrations.ArchiveKeyUpgrade;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Migrations
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class ArchiveKeyUpgradeTests(DatabaseFixture fx)
    {
        private async Task<List<string>> UpgradeAsync(int batchSize = 5, Action<int>? batchCommitted = null,
            CancellationToken token = default)
        {
            var log = new List<string>();

            await new ArchiveKeyUpgradeRunner(fx.ConnectionString, log.Add, batchSize, batchCommitted, token)
                .RunAsync();

            return log;
        }

        private static void CancelOnSecondBatch(CancellationTokenSource source, int batches)
        {
            if (batches == 2)
            {
                source.Cancel();
            }
        }

        private static Task<string> FingerprintAsync(ArchiveKeyUpgradeSeed seed)
        {
            return seed.ScalarAsync<string>("""
                                            select md5(
                                              (select coalesce(string_agg(to_jsonb(t)::text || t.xmin::text, '|' order by t."Id"), '') from "ArchiveKey" t where t."EntityAnalysisModelInstanceEntryGuid" = any(@guids)) ||
                                              (select coalesce(string_agg(to_jsonb(t)::text || t.xmin::text, '|' order by t."Id"), '') from "ArchiveKeyVersion" t where t."EntityAnalysisModelInstanceEntryGuid" = any(@guids)) ||
                                              (select coalesce(string_agg(to_jsonb(t)::text || t.xmin::text, '|' order by t."Id"), '') from "ArchiveKeyReindex" t where t."EntityAnalysisModelId" = any(@models)) ||
                                              (select coalesce(string_agg(to_jsonb(t)::text || t.xmin::text, '|' order by t."Id"), '') from "EntityAnalysisModelRequestXpath" t where t."EntityAnalysisModelId" = any(@models)) ||
                                              (select coalesce(string_agg(to_jsonb(t)::text || t.xmin::text, '|' order by t."Id"), '') from "EntityAnalysisModelRequestXpathVersion" t where t."EntityAnalysisModelId" = any(@models)) ||
                                              (select coalesce(string_agg(to_jsonb(t)::text || t.xmin::text, '|' order by t."Id"), '') from "Archive" t where t."EntityAnalysisModelId" = any(@models)))
                                            """, ("guids", seed.Guids.ToArray()), ("models", seed.Models.ToArray()));
        }

        private async Task AssertEndStateAsync(ArchiveKeyUpgradeSeed seed)
        {
            await using var dbContext = fx.GetDbContext();
            var guids = seed.Guids.ToList();
            var models = seed.Models.ToList();

            var keys = await dbContext.ArchiveKey.Where(k => guids.Contains(k.EntityAnalysisModelInstanceEntryGuid))
                .ToListAsync();

            var live = keys.Where(k => k.Deleted == 0).ToList();

            live.GroupBy(k => (k.EntityAnalysisModelInstanceEntryGuid, k.ProcessingTypeId, k.Key))
                .Should().OnlyContain(g => g.Count() == 1, "every identity has exactly one live key");

            for (var i = 0; i < ArchiveKeyUpgradeSeed.RowsA; i++)
            {
                AssertKeys(live, seed.GuidsA[i], ExpectedA(seed, i));
            }

            for (var i = 0; i < ArchiveKeyUpgradeSeed.RowsB; i++)
            {
                AssertKeys(live, seed.GuidsB[i], [
                    // ReSharper disable once AccessToModifiedClosure
                    (1, "AccountId", k => k.KeyValueString == $"B{i}"),
                    // ReSharper disable once AccessToModifiedClosure
                    (1, "OnlyB", k => k.KeyValueString == $"ob{i}")
                ]);
            }

            var original = live.Single(k =>
                k.EntityAnalysisModelInstanceEntryGuid == seed.GuidsA[3] && k.Key == "AccountId");
            original.Version.Should().Be(2);

            (await dbContext.ArchiveKeyVersion.Where(v => v.ArchiveKeyId == original.Id).ToListAsync())
                .Should().ContainSingle().Which.KeyValueString.Should().Be("WRONG");

            foreach (var (row, type, key) in new[]
                     {
                         (4, (byte)1, "AccountId"), (5, (byte)5, "Shared"), (6, (byte)1, "Quantity"), (8, (byte)3, "Fn")
                     })
            {
                var identity = keys.Where(k => k.EntityAnalysisModelInstanceEntryGuid == seed.GuidsA[row]
                                               && k.ProcessingTypeId == type && k.Key == key
                                               && (k.KeyValueLong == null || type != 5)).ToList();

                var kept = identity.Single(k => k.Deleted == 0);
                var removed = identity.Single(k => k.Deleted == 1);
                kept.Id.Should().BeLessThan(removed.Id, "the lowest identity is kept");
                removed.DeletedUser.Should().Be(ArchiveKeyUpgradeIdentity.DedupeUser);
                removed.DeletedDate.Should().NotBeNull();
            }

            keys.Where(k => k.EntityAnalysisModelInstanceEntryGuid == seed.GuidsA[7] && k.Key == "AccountId")
                .Should().HaveCount(2)
                .And.ContainSingle(k => k.Deleted == 1 && k.KeyValueString == "OLD" && k.DeletedUser == null);

            keys.Where(k => k.ProcessingTypeId == 5 && k.KeyValueLong != null).Should().BeEmpty(
                "no TTL counter key remains under the processing type of the abstraction rules");

            var reindex = await dbContext.ArchiveKeyReindex
                .Where(r => models.Contains(r.EntityAnalysisModelId) && r.Deleted == 0)
                .ToListAsync();

            reindex.Should().HaveCount(16);

            reindex.Should().OnlyContain(r => r.StatusId == (short)ArchiveKeyReindexStatus.Indexed
                                              && r.RequestKindId == (short)ArchiveKeyReindexRequestKind.Upgrade
                                              && r.SampleMismatched == 0 && r.CompletedDate != null
                                              && r.LastArchiveId == r.HighWaterMarkId && r.ErrorCode == null
                                              && r.TenantRegistryId == seed.TenantId);

            reindex.Sum(r => r.SampleCompared).Should().BeGreaterThan(0);

            foreach (var row in reindex)
            {
                var modelGuids = row.EntityAnalysisModelId == seed.ModelA ? seed.GuidsA : seed.GuidsB;

                row.Scanned.Should().Be(modelGuids.Count, row.Key);
                (row.WithValue - row.CastFailed).Should().Be(
                    live.Count(k => modelGuids.Contains(k.EntityAnalysisModelInstanceEntryGuid)
                                    && k.ProcessingTypeId == row.ProcessingTypeId && k.Key == row.Key),
                    $"{row.Key} reconciles");
            }

            var quantity = reindex.Single(r => r.Key == "Quantity");
            quantity.CastFailed.Should().Be(1);
            quantity.WithValue.Should().Be(ArchiveKeyUpgradeSeed.RowsA - 1);

            reindex.Single(r => r.Key == "Amount_Usd").JsonPath.Should().Equal("payload", "Amount_Usd");
            reindex.Single(r => r.Key == "Http").JsonPath.Should().Equal("httpAdaptation", "Http", "value");
            reindex.Single(r => r.ProcessingTypeId == 13).Key.Should().Be("Shared");
            reindex.Single(r => r.ProcessingTypeId == 5).Key.Should().Be("Shared");
            reindex.Single(r => r.Key == "Rule").ExtractionId.Should().Be((short)ArchiveKeyExtraction.Presence);
            reindex.Should().NotContain(r => r.Key == "NotFlagged");

            await AssertIndexesAndFlagsAsync(seed);
        }

        private static async Task AssertIndexesAndFlagsAsync(ArchiveKeyUpgradeSeed seed)
        {
            (await seed.ScalarAsync(
                    "select count(*) from pg_index i join pg_class c on c.oid = i.indexrelid where c.relname = 'IX_ArchiveKey_Entry_Kind_Key' and i.indisvalid and i.indisunique"))
                .Should().Be(1);
            (await seed.ScalarAsync("select count(*) from pg_class where relname = 'IX_ArchiveKey_Entry_Request'"))
                .Should().Be(1);
            (await seed.ScalarAsync(
                    "select count(*) from pg_indexes where indexname = 'IX_ArchiveKey_Key_KeyValueFloat_Partial' and indexdef like '%WHERE (\"Deleted\" = 0)'"))
                .Should().Be(1);
            (await seed.ScalarAsync(
                    "select count(*) from pg_indexes where indexname = 'IX_ArchiveKey_Key_KeyValueFloat' and indexdef not like '%WHERE%'"))
                .Should().Be(1);
            (await seed.ScalarAsync("select count(*) from pg_class where relname = any(@names)",
                ("names", new[] { seed.UnflaggedIndex }))).Should().Be(1);
            (await seed.ScalarAsync("select count(*) from pg_class where relname = any(@names)",
                ("names", new[] { seed.OrphanIndex }))).Should().Be(1);
            (await seed.ScalarAsync(
                    "select count(*) from pg_indexes where tablename = 'Archive' and indexname in ('PK_Archive', 'IX_Archive_Json', 'IX_Archive_EntityAnalysisModelInstanceEntryGuid', 'IX_Archive_CreatedDate', 'IX_Archive_ReferenceDate')"))
                .Should().Be(5);

            (await seed.ScalarAsync(
                "select \"ReportTable\" from \"EntityAnalysisModelRequestXpath\" where \"Id\" = @id",
                ("id", seed.UnflaggedXPathId))).Should().Be(1);
            (await seed.ScalarAsync("select \"Version\" from \"EntityAnalysisModelRequestXpath\" where \"Id\" = @id",
                ("id", seed.UnflaggedXPathId))).Should().Be(1);
            (await seed.ScalarAsync(
                "select count(*) from \"EntityAnalysisModelRequestXpathVersion\" where \"EntityAnalysisModelRequestXpathId\" = @id and \"ReportTable\" = 1",
                ("id", seed.UnflaggedXPathId))).Should().Be(2);
            (await seed.ScalarAsync(
                "select count(*) from \"EntityApproval\" where \"EntityApprovalKindId\" = 6 and \"EntityId\" = @id",
                ("id", seed.UnflaggedXPathId))).Should().Be(0);
            (await seed.ScalarAsync(
                "select coalesce(sum(\"ReportTable\"), 0) from \"EntityAnalysisModelRequestXpath\" where \"EntityAnalysisModelId\" = @model and \"Name\" = 'NotFlagged'",
                ("model", seed.ModelA))).Should().Be(0);
        }

        private static List<(byte Type, string Key, Func<ArchiveKey, bool> Check)> ExpectedA(ArchiveKeyUpgradeSeed seed,
            int i)
        {
            var expected = new List<(byte, string, Func<ArchiveKey, bool>)>
            {
                (1, "AccountId", k => k.KeyValueString == $"A{i}"),
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                (1, "Amount_Usd", k => k.KeyValueFloat == 10.5 + i),
                (1, "Approved", k => k.KeyValueBoolean == (i % 2 == 0 ? 1 : 0)),
                (1, "Secret", k => k.KeyValueString == $"{ArchiveKeyUpgradeSeed.Ciphertext}{i}=="),
                (1, seed.UnflaggedName, k => k.KeyValueString == $"U{i}"),
                (1, "ScriptProp", k => k.KeyValueString == $"S{i}"),
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                (3, "Fn", k => k.KeyValueFloat == 4.5),
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                (5, "Shared", k => k.KeyValueFloat == 2.25 + i && k.KeyValueLong == null),
                (13, "Shared", k => k.KeyValueLong == 7 + i && k.KeyValueFloat == null),
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                (6, "Calc", k => k.KeyValueFloat == 0.5),
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                (9, "Http", k => k.KeyValueFloat == 0.75)
            };

            if (i is not (9 or 10))
            {
                expected.Add((1, "Quantity", k => k.KeyValueInteger == i));
            }

            if (i < 6)
            {
                expected.Add((1, "SeenDate", k => k.KeyValueDate == ArchiveKeyUpgradeSeed.SeenDate));
            }

            if (i % 3 == 0)
            {
                expected.Add((11, "Rule", k => k.KeyValueBoolean == 1));
            }

            return expected;
        }

        private static void AssertKeys(List<ArchiveKey> live, Guid guid,
            List<(byte Type, string Key, Func<ArchiveKey, bool> Check)> expected)
        {
            var actual = live.Where(k => k.EntityAnalysisModelInstanceEntryGuid == guid).ToList();

            actual.Select(k => (k.ProcessingTypeId, k.Key)).Should().BeEquivalentTo(
                expected.Select(e => ((byte?)e.Type, (string?)e.Key)), $"the keys of {guid}");

            foreach (var (type, key, check) in expected)
            {
                check(actual.Single(k => k.ProcessingTypeId == type && k.Key == key)).Should()
                    .BeTrue($"{key} of {guid} carries its archived value");
            }
        }

        [Fact]
        public async Task EveryFlaggedFieldOfEveryKindIsKeyedForItsWholeHistoryAndTheBookkeepingReconcilesAsync()
        {
            await using var seed = await ArchiveKeyUpgradeSeedScope.CreateAsync(fx);

            var log = await UpgradeAsync();

            await AssertEndStateAsync(seed.Value);

            log.Should().Contain(l => l.Contains("finished", StringComparison.Ordinal));
            // ReSharper disable once AccessToDisposedClosure
            log.Should().Contain(l => l.Contains(seed.Value.OrphanName, StringComparison.Ordinal));
        }

        [Fact]
        public async Task ASecondRunInsertsUpdatesAndDeletesNothingAsync()
        {
            await using var seed = await ArchiveKeyUpgradeSeedScope.CreateAsync(fx);

            await UpgradeAsync();
            var before = await FingerprintAsync(seed.Value);

            await UpgradeAsync();

            (await FingerprintAsync(seed.Value)).Should().Be(before);
            await AssertEndStateAsync(seed.Value);
        }

        [Fact]
        public async Task AnInterruptedUpgradeHasCommittedItsBatchesAndResumesToTheSameEndStateAsync()
        {
            await using var seed = await ArchiveKeyUpgradeSeedScope.CreateAsync(fx);
            using var source = new CancellationTokenSource();

            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            var interrupted = () => UpgradeAsync(5, batches => CancelOnSecondBatch(source, batches), source.Token);

            await interrupted.Should().ThrowAsync<OperationCanceledException>();

            await using (var dbContext = fx.GetDbContext())
            {
                var running = await dbContext.ArchiveKeyReindex
                    // ReSharper disable once AccessToDisposedClosure
                    // ReSharper disable once MethodSupportsCancellation
                    .Where(r => seed.Value.Models.Contains(r.EntityAnalysisModelId)).ToListAsync();

                running.Should().NotBeEmpty().And.OnlyContain(r => r.StatusId == (short)ArchiveKeyReindexStatus.Running
                                                                   && r.LastArchiveId > 0 &&
                                                                   r.LastArchiveId < r.HighWaterMarkId,
                    "two batches were committed and the cursor says where");

                var first = seed.Value.GuidsA[0];

                // ReSharper disable once MethodSupportsCancellation
                (await dbContext.ArchiveKey.CountAsync(k => k.EntityAnalysisModelInstanceEntryGuid == first
                                                            && k.Key == "Amount_Usd" && k.Deleted == 0)).Should().Be(1);

                var last = seed.Value.GuidsB[^1];

                // ReSharper disable once MethodSupportsCancellation
                (await dbContext.ArchiveKey.CountAsync(k => k.EntityAnalysisModelInstanceEntryGuid == last
                                                            && k.Key == "OnlyB")).Should().Be(0);
            }

            var resumed = 0;

            // ReSharper disable once MethodSupportsCancellation
            await UpgradeAsync(5, batches => resumed = batches);

            resumed.Should().Be(2, "the resumed walk reads only what the interrupted one had not");

            await AssertEndStateAsync(seed.Value);
        }
    }
}