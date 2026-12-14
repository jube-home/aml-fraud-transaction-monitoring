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
using Jube.Data.Context;
using Jube.Data.Query.GetArchiveKeyIndexStatisticsQuery;
using Jube.Data.Query.GetArchiveKeyKeyEstimateQuery;
using Jube.Data.Query.GetArchiveKeyReindexListQuery;
using Jube.Data.Query.GetArchiveKeyTableStatisticsQuery;
using Jube.Dto.Options;
using Jube.Service.Exceptions.Repository.ArchiveKeyStatistics;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ArchiveKeyStatistics;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ApplicationRole;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Jube.Test.Service.Repository.ArchiveKeyReindex;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Npgsql;
using Xunit;

namespace Jube.Test.Service.Repository.ArchiveKeyStatistics
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyStatisticsServiceTests(DatabaseFixture fx)
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static Task<ArchiveKeyStatisticsService> ServiceAsync(DbContext dbContext, string? userName)
        {
            return ArchiveKeyStatisticsService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), TestLog.NoOp);
        }

        private static GetArchiveKeyIndexStatisticsQueryDto Index(string name, bool valid = true, bool unique = false,
            long scans = 10, string? predicate = "(\"Deleted\" = 0)")
        {
            return new GetArchiveKeyIndexStatisticsQueryDto
            {
                IndexName = name, IndexSizeBytes = 8192, IndexScans = scans, IsUnique = unique, IsValid = valid,
                Predicate = predicate, Definition = "CREATE INDEX " + name
            };
        }

        private static GetArchiveKeyTableStatisticsQueryDto Table(string name = "ArchiveKey", long live = 1000,
            long dead = 0, long modifications = 0, DateTime? analysed = null, double estimated = 1000)
        {
            return new GetArchiveKeyTableStatisticsQueryDto
            {
                TableName = name, EstimatedRows = estimated, LiveTuples = live, DeadTuples = dead,
                ModificationsSinceAnalyse = modifications, LastAnalyseDate = analysed ?? DateTime.UtcNow
            };
        }

        private static GetArchiveKeyReindexListQueryDto Field(ArchiveKeyReindexStatus status,
            DateTime? requested = null)
        {
            return new GetArchiveKeyReindexListQueryDto
            {
                Row = new Data.Poco.ArchiveKeyReindex
                {
                    Guid = Guid.NewGuid(), StatusId = (short)status, Key = "K",
                    RequestedDate = requested ?? DateTime.UtcNow
                },
                EntityAnalysisModelName = "M", TenantName = "T"
            };
        }

        private static List<string> CodesOf(
            IEnumerable<Jube.Dto.Repository.ArchiveKeyStatistics.ArchiveKeyStatisticsFindingDto> findings)
        {
            return [.. findings.Select(s => s.Code)];
        }

        [Fact]
        public async Task AServiceIsRefusedWithoutAnAuthenticatedUserOrATenantAsync()
        {
            await using var dbContext = fx.GetDbContext();

            // ReSharper disable once AccessToDisposedClosure
            await ((Func<Task>)(() => ServiceAsync(dbContext, null))).Should().ThrowAsync<NotAuthenticatedException>();
            // ReSharper disable once AccessToDisposedClosure
            await ((Func<Task>)(() => ServiceAsync(dbContext, fx.Seed.UserNoTenant)))
                .Should().ThrowAsync<NotAuthenticatedException>();
        }

        [Fact]
        public async Task OnlyTheLandlordMayReadTheStatisticsAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await ((Func<Task>)(() => service.GetAsync())).Should().ThrowAsync<ForbiddenException>();

            ArchiveKeyStatisticsService.RequiresLandlord.Should().BeTrue();
            ArchiveKeyStatisticsService.RequiredPermissions.Should().BeEmpty();
        }

        [Fact]
        public async Task ACancelledCallerStopsTheStatisticsReadAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            using var source = new CancellationTokenSource();
            await source.CancelAsync();

            // ReSharper disable once AccessToDisposedClosure
            await ((Func<Task>)(() => service.GetAsync(source.Token))).Should()
                .ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task TheLandlordReadsTheTablesTheIndexesTheEstimatesAndTheFieldCountersAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            var indexed = await scenario.InsertAsync(scenario.A, "Amount", ArchiveKeyReindexStatus.Indexed, 6, r =>
            {
                r.HighWaterMarkId = 900;
                r.Scanned = 900;
                r.WithValue = 800;
                r.Inserted = 790;
                r.Updated = 10;
                r.CastFailed = 5;
                r.SampleCompared = 500;
                r.SampleMismatched = 1;
                r.CompletedDate = DateTime.UtcNow;
            });

            await using var dbContext = fx.GetDbContext();

            var statistics = await (await ServiceAsync(dbContext, fx.Seed.LandlordUser)).GetAsync();

            statistics.ReadDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(5));
            statistics.ArchiveKeyTable.Should().NotBeNull();
            statistics.ArchiveKeyTable!.TableName.Should().Be("ArchiveKey");
            statistics.ArchiveKeyTable.TotalSizeBytes.Should()
                .BeGreaterThanOrEqualTo(statistics.ArchiveKeyTable.TableSizeBytes);
            statistics.ArchiveTable.Should().NotBeNull();
            statistics.Indexes.Should().NotBeEmpty();

            var unique = statistics.Indexes.Single(s => s.IndexName == ArchiveKeyStatisticsService.UniqueIndexName);

            unique.IsUnique.Should().BeTrue();
            unique.IsValid.Should().BeTrue();
            unique.Predicate.Should().Contain("Deleted");

            var counters = statistics.Fields.Single(s => s.Guid == indexed.Guid);

            counters.Key.Should().Be("Amount");
            counters.TenantName.Should().NotBeNullOrEmpty();
            counters.EntityAnalysisModelName.Should().Be(scenario.A.Name);
            counters.WithValue.Should().Be(800);
            counters.Inserted.Should().Be(790);
            counters.Updated.Should().Be(10);
            counters.CastFailed.Should().Be(5);
            counters.SampleCompared.Should().Be(500);
            counters.SampleMismatched.Should().Be(1);
            counters.HighWaterMarkId.Should().Be(900);
        }

        [Fact]
        public async Task AFieldThatFailedAndAFieldLongAwaitingSynchronisationAreReportedAsFindingsAsync()
        {
            await using var scenario = await ArchiveKeyReindexServiceScenario.CreateAsync(fx);

            await scenario.InsertAsync(scenario.A, "Broken", ArchiveKeyReindexStatus.Failed);

            await scenario.InsertAsync(scenario.A, "Waiting", ArchiveKeyReindexStatus.AwaitingSynchronisation, 6,
                r => r.RequestedDate = DateTime.UtcNow.AddHours(-3));

            await using var dbContext = fx.GetDbContext();

            var statistics = await (await ServiceAsync(dbContext, fx.Seed.LandlordUser)).GetAsync();

            var failed = statistics.Findings.Single(s => s.Code == ArchiveKeyFindingCodes.FieldsFailed);
            var waiting =
                statistics.Findings.Single(s => s.Code == ArchiveKeyFindingCodes.FieldsAwaitingSynchronisation);

            failed.Message.Should().Contain("failed");
            waiting.Message.Should().Contain("60");
        }

        [Fact]
        public async Task FindingsNameAnInvalidIndexAMissingUniqueIndexAMissingFilterAndTheLegacyIndexAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var findings = service.Findings([Table()],
            [
                Index("IX_ArchiveKey_Key_KeyValueString", valid: false),
                Index("IX_ArchiveKey_Key_KeyValueInteger", predicate: null),
                Index(ArchiveKeyStatisticsService.LegacyRequestIndexName, unique: true),
                Index("IX_ArchiveKey_EntryGuid_Fk", predicate: null)
            ], [], DateTime.UtcNow);

            var codes = CodesOf(findings);

            codes.Should().Contain(ArchiveKeyFindingCodes.IndexInvalid);
            codes.Should().Contain(ArchiveKeyFindingCodes.UniqueIndexAbsent);
            codes.Should().Contain(ArchiveKeyFindingCodes.PartialPredicateMissing);
            codes.Should().Contain(ArchiveKeyFindingCodes.LegacyRequestIndexPresent);

            findings.Single(s => s.Code == ArchiveKeyFindingCodes.PartialPredicateMissing).Subject
                .Should().Be("IX_ArchiveKey_Key_KeyValueInteger");

            findings.Single(s => s.Code == ArchiveKeyFindingCodes.IndexInvalid).Message
                .Should().Contain("IX_ArchiveKey_Key_KeyValueString");
        }

        [Fact]
        public async Task AHealthySetOfIndexesTablesAndFieldsProducesNoFindingsAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var findings = service.Findings([Table(), Table("Archive")],
            [
                Index(ArchiveKeyStatisticsService.UniqueIndexName, unique: true),
                Index("IX_ArchiveKey_Key_KeyValueString"),
                Index("IX_ArchiveKey_EntryGuid_Fk", predicate: null)
            ], [Field(ArchiveKeyReindexStatus.Indexed)], DateTime.UtcNow);

            findings.Should().BeEmpty();
        }

        [Fact]
        public async Task AnIndexNeverScannedStaleStatisticsAndManyDeadRowsAreFindingsAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var findings = service.Findings(
                [
                    Table(modifications: 900_000, live: 1_000_000, analysed: DateTime.UtcNow.AddDays(-30)),
                    Table("Archive", live: 500_000, dead: 400_000)
                ],
                [
                    Index(ArchiveKeyStatisticsService.UniqueIndexName, unique: true),
                    Index("IX_ArchiveKey_Key_KeyValueDate", scans: 0)
                ], [], DateTime.UtcNow);

            var codes = CodesOf(findings);

            codes.Should().Contain(ArchiveKeyFindingCodes.IndexNeverScanned);
            codes.Should().Contain(ArchiveKeyFindingCodes.StatisticsStale);
            codes.Should().Contain(ArchiveKeyFindingCodes.DeadTuplesHigh);

            findings.Single(s => s.Code == ArchiveKeyFindingCodes.StatisticsStale).Subject.Should().Be("ArchiveKey");
            findings.Single(s => s.Code == ArchiveKeyFindingCodes.DeadTuplesHigh).Subject.Should().Be("Archive");
        }

        [Fact]
        public async Task FindingsCarryASeverityAMeaningAndAnActionAndComeMostPressingFirstAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var findings = service.Findings([Table()],
            [
                Index(ArchiveKeyStatisticsService.UniqueIndexName, unique: true),
                Index("IX_ArchiveKey_Key_KeyValueDate", scans: 0),
                Index("IX_ArchiveKey_Key_KeyValueString", valid: false)
            ], [], DateTime.UtcNow);

            findings.Select(s => s.SeverityId).Should().Equal((int)ArchiveKeyFindingSeverity.ActionRequired,
                (int)ArchiveKeyFindingSeverity.Information);
            findings.Should().OnlyContain(c => c.Meaning.Length > 0 && c.Action.Length > 0);
        }

        [Theory]
        [InlineData("IX_ArchiveKey_Key_KeyValueFloat", null, ArchiveKeyFindingSeverity.Information)]
        [InlineData("IX_ArchiveKey_Key_KeyValueDate_Partial", "(\"Deleted\" = 0)",
            ArchiveKeyFindingSeverity.Information)]
        [InlineData(ArchiveKeyStatisticsService.ForeignKeyIndexName, null, ArchiveKeyFindingSeverity.Information)]
        [InlineData("IX_Custom", null, ArchiveKeyFindingSeverity.Advisory)]
        public async Task AnIndexNeverScannedIsGradedByWhetherThePlatformKeepsItAsync(string name, string? predicate,
            ArchiveKeyFindingSeverity severity)
        {
            await using var dbContext = fx.GetDbContext();

            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var findings = service.Findings([Table()],
            [
                Index(ArchiveKeyStatisticsService.UniqueIndexName, unique: true),
                Index(name, scans: 0, predicate: predicate),
                Index("IX_ArchiveKey_Key_KeyValueFloat_Partial")
            ], [], DateTime.UtcNow);

            var finding = findings.Single(s => s.Code == ArchiveKeyFindingCodes.IndexNeverScanned);

            finding.SeverityId.Should().Be((int)severity);

            if (name == "IX_ArchiveKey_Key_KeyValueFloat")
            {
                finding.Meaning.Should().Contain("IX_ArchiveKey_Key_KeyValueFloat_Partial");
            }
        }

        [Fact]
        public async Task ATableNeverAnalysedWithRowsIsStaleButAnEmptyOneIsNotAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var service = await ServiceAsync(dbContext, fx.Seed.LandlordUser);

            var never = Table(live: 10, estimated: 10);
            never.LastAnalyseDate = null;

            var empty = Table("Archive", live: 0, estimated: 0);
            empty.LastAnalyseDate = null;

            var indexes = new[] { Index(ArchiveKeyStatisticsService.UniqueIndexName, unique: true) };

            var stale = service.Findings([never, empty], indexes, [], DateTime.UtcNow);

            stale.Where(w => w.Code == ArchiveKeyFindingCodes.StatisticsStale).Select(s => s.Subject)
                .Should().Equal("ArchiveKey");
        }

        [Fact]
        public async Task EveryStatisticsStatementReadsTheCatalogueAndNeverScansArchiveKeyOrArchiveAsync()
        {
            var statements = new Dictionary<string, string>
            {
                ["tables"] = GetArchiveKeyTableStatisticsQuery.Statement,
                ["indexes"] = GetArchiveKeyIndexStatisticsQuery.Statement,
                ["estimates"] = GetArchiveKeyKeyEstimateQuery.Statement
            };

            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);

            foreach (var (name, statement) in statements)
            {
                await using var command = new NpgsqlCommand("EXPLAIN (COSTS OFF) " + statement, connection);
                await using var reader = await command.ExecuteReaderAsync();

                var plan = new List<string>();

                while (await reader.ReadAsync())
                {
                    plan.Add(reader.GetString(0));
                }

                var text = string.Join("\n", plan);

                text.Should().NotContain("on \"ArchiveKey\"", name);
                text.Should().NotContain("on \"Archive\"", name);
                text.Should().NotContain("Index Scan using \"IX_ArchiveKey", name);
                text.Should().NotContain("Index Only Scan using \"IX_ArchiveKey", name);
                text.Should().NotContain("Bitmap Heap Scan on \"Archive", name);
            }
        }

        [FactIfRestrictedApplicationRole]
        public async Task TheStatisticsReadAsTheRestrictedApplicationRoleAsync()
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                fx.ApplicationConnectionString, TestLog.NoOp);

            var statistics = await (await ServiceAsync(dbContext, fx.Seed.LandlordUser)).GetAsync();

            fx.RunsAsRestrictedApplicationRole.Should().BeTrue();
            statistics.ArchiveKeyTable.Should().NotBeNull();
            statistics.Indexes.Should().NotBeEmpty();
            statistics.Indexes.Should().Contain(c => c.IndexName == ArchiveKeyStatisticsService.UniqueIndexName);
        }
    }
}