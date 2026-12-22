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
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Service.Query.ArchiveKeyReindex;
using Jube.Service.Query.ArchiveKeyReindex.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;
using Xunit;

namespace Jube.Test.Service.Query.ArchiveKeyReindex
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyReindexJobTests(DatabaseFixture fx)
    {
        private const string ClaimedBy = "ZzTestReindexNode";

        private static readonly ArchiveKeyReindexOptions fast = new(7, 0, 0);

        private async Task<(ArchiveKeyReindexScenario Scenario, Guid Source)> SeededAsync(int rows,
            string name = "AccountId", int dataType = 1)
        {
            var scenario = await ArchiveKeyReindexScenario.CreateAsync(fx);

            try
            {
                await scenario.ArchiveAsync(rows, ArchiveKeyReindexScenario.Payload);

                var source = Guid.NewGuid();
                var instance = scenario.Instance("A");

                await scenario.NodeAsync(instance);
                await scenario.SnapshotAsync(instance, ArchiveKeyReindexScenario.Declare(name, dataType, source));

                return (scenario, source);
            }
            catch
            {
                await scenario.DisposeAsync();

                throw;
            }
        }

        [Fact]
        public async Task AFieldFlaggedAfterHistoryEndsIndexedWithOneKeyForEveryEarlierArchiveRowAsync()
        {
            var (scenario, source) = await SeededAsync(30_000);

            await using (scenario)
            {
                var summary = await scenario.Job(new ArchiveKeyReindexOptions(10_000, 0, 0))
                    .RunCycleAsync(ClaimedBy);

                summary.Walk.Indexed.Should().Be(1);

                var row = await scenario.RowAsync(source);
                var keys = await scenario.KeysAsync("AccountId");

                row.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Indexed);
                row.CompletedDate.Should().NotBeNull();
                row.ErrorCode.Should().BeNull();
                row.LastArchiveId.Should().Be(row.HighWaterMarkId);
                row.Scanned.Should().Be(30_000);
                row.Inserted.Should().Be(30_000);
                row.SampleMismatched.Should().Be(0);
                keys.Should().HaveCount(30_000);
                keys.Select(s => s.EntityAnalysisModelInstanceEntryGuid).Distinct().Should().HaveCount(30_000);
                keys.Should().OnlyContain(c => c.ProcessingTypeId == 1 && c.KeyValueString != null);
            }
        }

        [Fact]
        public async Task ASecondRunInsertsAndUpdatesNothingAndLeavesEveryVersionAloneAsync()
        {
            var (scenario, source) = await SeededAsync(20);

            await using (scenario)
            {
                await scenario.Job(fast).RunCycleAsync(ClaimedBy);

                var before = await scenario.KeysAsync("AccountId");

                await scenario.UpdateRowAsync(source,
                    "\"StatusId\" = 2, \"EligibleDate\" = now() at time zone 'utc', \"StartedDate\" = NULL, \"CompletedDate\" = NULL, \"HighWaterMarkId\" = 0, \"LastArchiveId\" = 0");

                await scenario.Job(fast).RunCycleAsync(ClaimedBy);

                var row = await scenario.RowAsync(source);
                var after = await scenario.KeysAsync("AccountId");

                row.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Indexed);
                row.RunCount.Should().Be(2);
                row.Scanned.Should().Be(20);
                row.WithValue.Should().Be(20);
                row.Inserted.Should().Be(0);
                row.Updated.Should().Be(0);
                after.Should().HaveCount(20);
                after.Select(s => (s.Id, s.Version)).Should().BeEquivalentTo(before.Select(s => (s.Id, s.Version)));
            }
        }

        [Fact]
        public async Task AWalkStoppedByItsCycleBudgetKeepsItsPlaceAndFinishesInLaterCyclesWithoutDuplicatesAsync()
        {
            var (scenario, source) = await SeededAsync(25);

            await using (scenario)
            {
                var job = scenario.Job(new ArchiveKeyReindexOptions(5, 0, 0, 0));

                var first = await job.RunCycleAsync(ClaimedBy);
                var midway = await scenario.RowAsync(source);

                first.Walk.MoreToWalk.Should().BeTrue();
                midway.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Running);
                midway.ClaimedBy.Should().BeNull();
                midway.LastArchiveId.Should().BeGreaterThan(0).And.BeLessThan(midway.HighWaterMarkId);

                var cycles = 1;

                while (cycles < 20 && (await scenario.RowAsync(source)).StatusId !=
                       (short)ArchiveKeyReindexStatus.Indexed)
                {
                    await job.RunCycleAsync(ClaimedBy);
                    cycles++;
                }

                var row = await scenario.RowAsync(source);
                var keys = await scenario.KeysAsync("AccountId");

                cycles.Should().BeGreaterThan(2);
                row.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Indexed);
                row.RunCount.Should().Be(1);
                row.Scanned.Should().Be(25);
                keys.Should().HaveCount(25);
                keys.Select(s => s.EntityAnalysisModelInstanceEntryGuid).Distinct().Should().HaveCount(25);
            }
        }

        [Fact]
        public async Task AClaimThatWentQuietMidWalkIsRecoveredAndResumesFromTheStoredCursorAsync()
        {
            var (scenario, source) = await SeededAsync(25);

            await using (scenario)
            {
                await scenario.Job(new ArchiveKeyReindexOptions(5, 0, 0, 0)).RunCycleAsync(ClaimedBy);

                var midway = await scenario.RowAsync(source);

                await scenario.UpdateRowAsync(source,
                    "\"ClaimedBy\" = 'ZzTestDeadNode', \"HeartbeatDate\" = now() at time zone 'utc' - interval '1 hour'");

                await scenario.Job(fast).RunCycleAsync(ClaimedBy);

                var row = await scenario.RowAsync(source);
                var keys = await scenario.KeysAsync("AccountId");

                midway.LastArchiveId.Should().BeGreaterThan(0);
                row.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Indexed);
                row.RunCount.Should().Be(1);
                row.Scanned.Should().Be(25);
                row.Inserted.Should().Be(25);
                keys.Should().HaveCount(25);
            }
        }

        [Fact]
        public async Task AValueThatCannotBeCastIsCountedAndSkippedWhileTheRestAreKeyedAsync()
        {
            var (scenario, source) = await SeededAsync(10, "Quantity", 2);

            await using (scenario)
            {
                await scenario.Job(fast).RunCycleAsync(ClaimedBy);

                var row = await scenario.RowAsync(source);
                var keys = await scenario.KeysAsync("Quantity");

                row.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Indexed);
                row.WithValue.Should().Be(10);
                row.CastFailed.Should().Be(1);
                row.Inserted.Should().Be(9);
                keys.Should().HaveCount(9);
                keys.Should().OnlyContain(c => c.KeyValueInteger != null);
            }
        }

        [Fact]
        public async Task AnEncryptedRequestValueIsCopiedAsTheCiphertextStoredInTheArchivedJsonAsync()
        {
            var (scenario, _) = await SeededAsync(5, "Secret");

            await using (scenario)
            {
                await scenario.Job(fast).RunCycleAsync(ClaimedBy);

                var keys = await scenario.KeysAsync("Secret");

                keys.Should().HaveCount(5);
                keys.Select(s => s.KeyValueString).Should().BeEquivalentTo(
                    Enumerable.Range(0, 5).Select(i => $"{ArchiveKeyReindexScenario.Ciphertext}{i}=="));
            }
        }

        [Fact]
        public async Task AKeyThatDiffersFromTheArchivedJsonIsCorrectedWithAVersionBumpAndTheOldValueKeptAsync()
        {
            var (scenario, _) = await SeededAsync(6);

            await using (scenario)
            {
                await using (var dbContext = fx.GetDbContext())
                {
                    await dbContext.InsertAsync(new ArchiveKey
                    {
                        EntityAnalysisModelInstanceEntryGuid = scenario.Guids[3], ProcessingTypeId = 1,
                        Key = "AccountId", KeyValueString = "WRONG", Version = 1
                    });
                }

                await scenario.Job(fast).RunCycleAsync(ClaimedBy);

                var keys = await scenario.KeysAsync("AccountId");
                var corrected = keys.Single(s => s.EntityAnalysisModelInstanceEntryGuid == scenario.Guids[3]);

                await using var verify = fx.GetDbContext();

                var history = await verify.ArchiveKeyVersion
                    .Where(w => w.ArchiveKeyId == corrected.Id).ToListAsync();

                keys.Should().HaveCount(6);
                corrected.KeyValueString.Should().Be("A3");
                corrected.Version.Should().Be(2);
                history.Should().ContainSingle().Which.KeyValueString.Should().Be("WRONG");
                keys.Where(w => w.Id != corrected.Id).Should().OnlyContain(c => c.Version == 1);
            }
        }

        [Fact]
        public async Task AFailingBatchFailsTheFieldWithTheSqlStateAloneAndNeverTheDatabaseTextAsync()
        {
            var (scenario, source) = await SeededAsync(10);

            await using (scenario)
            {
                var name = $"ZzFail{scenario.Suffix}";

                await scenario.ExecuteAsync($"""
                                             CREATE OR REPLACE FUNCTION "{name}"() RETURNS trigger AS $$
                                             BEGIN RAISE EXCEPTION 'secret database text' USING ERRCODE = 'JB001'; END $$ LANGUAGE plpgsql
                                             """);

                await scenario.ExecuteAsync($"""
                                             CREATE TRIGGER "{name}" BEFORE INSERT ON "ArchiveKey" FOR EACH ROW
                                             WHEN (NEW."EntityAnalysisModelInstanceEntryGuid" = '{scenario.Guids[0]}') EXECUTE FUNCTION "{name}"()
                                             """);

                try
                {
                    await scenario.Job(fast).RunCycleAsync(ClaimedBy);
                }
                finally
                {
                    await scenario.ExecuteAsync($"DROP TRIGGER IF EXISTS \"{name}\" ON \"ArchiveKey\"");
                    await scenario.ExecuteAsync($"DROP FUNCTION IF EXISTS \"{name}\"()");
                }

                var row = await scenario.RowAsync(source);

                row.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Failed);
                row.ErrorCode.Should().Be("JB001");
                row.ClaimedBy.Should().BeNull();
                row.LastArchiveId.Should().Be(0);
            }
        }

        [Fact]
        public async Task ASecondRunnerIsBlockedWhileTheAdvisoryLockIsHeldAndWalksOnceItIsReleasedAsync()
        {
            var (scenario, source) = await SeededAsync(10);

            await using (scenario)
            {
                await using var holder = new NpgsqlConnection(fx.ConnectionString);
                await TransientStep.OpenAsync(holder);

                await using (var take = new NpgsqlCommand(
                                 $"select pg_advisory_lock({ArchiveKeyReindexJob.AdvisoryLockKey})",
                                 holder))
                {
                    await take.ExecuteNonQueryAsync();
                }

                var blocked = await scenario.Job(fast).RunCycleAsync(ClaimedBy);
                var waiting = await scenario.RowAsync(source);

                await using (var release = new NpgsqlCommand(
                                 $"select pg_advisory_unlock({ArchiveKeyReindexJob.AdvisoryLockKey})", holder))
                {
                    await release.ExecuteNonQueryAsync();
                }

                var walked = await scenario.Job(fast).RunCycleAsync(ClaimedBy);
                var done = await scenario.RowAsync(source);

                blocked.Walk.Blocked.Should().BeTrue();
                waiting.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Pending);
                walked.Walk.Blocked.Should().BeFalse();
                done.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Indexed);
            }
        }
    }
}