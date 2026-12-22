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
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Query.GetAskJoobyBenchmarkComparisonQuery;
using Jube.Data.Query.GetAskJoobyBenchmarkSummaryQuery;
using Jube.Dto.Options;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.Repository.AskJooby
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AskJoobyBenchmarkSummaryQueryTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private int profileId;

        private readonly List<long> instanceIds = [];

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            profileId = await dbContext.InsertWithInt32IdentityAsync(new AskJoobyModelProfile
            {
                Guid = Guid.NewGuid(),
                Name = $"{DatabaseFixture.Prefix}SummaryProfile{Guid.NewGuid():N}",
                Endpoint = "https://example.invalid/v1",
                Model = "test-model",
                MemoryTierId = (short)AskJoobyModelMemoryTier.Gpu16,
                CreatedUser = DatabaseFixture.Prefix,
                CreatedDate = DateTime.UtcNow
            });
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.AskJoobyBenchmarkProbeResult.Where(w => instanceIds.Contains(w.AskJoobyBenchmarkInstanceId))
                .DeleteAsync();
            await dbContext.AskJoobyBenchmarkAskResult.Where(w => instanceIds.Contains(w.AskJoobyBenchmarkInstanceId))
                .DeleteAsync();
            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.AskJoobyModelProfileId == profileId).DeleteAsync();
            await dbContext.AskJoobyModelProfile.Where(w => w.Id == profileId).DeleteAsync();
        }

        private async Task<long> NewInstanceAsync(AskJoobyBenchmarkKind kind = AskJoobyBenchmarkKind.Benchmark)
        {
            await using var dbContext = fx.GetDbContext();

            var id = await dbContext.InsertWithInt64IdentityAsync(new AskJoobyBenchmarkInstance
            {
                Guid = Guid.NewGuid(),
                AskJoobyModelProfileId = profileId,
                KindId = (short)kind,
                StatusId = (short)AskJoobyBenchmarkStatus.Succeeded,
                Model = "test-model",
                EndpointHost = "example.invalid",
                MaxAsks = 10,
                MaxTokens = 1000,
                EgressConfirmedUser = DatabaseFixture.Prefix,
                EgressConfirmedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix,
                CreatedDate = DateTime.UtcNow
            });

            instanceIds.Add(id);

            return id;
        }

        private async Task AddAskAsync(long instanceId, string askId, short area, short repeat, short passed,
            short errorKind, int expectedTotal, int expectedCalled, int toolCalls, int failedCalls, long durationMs)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertWithInt64IdentityAsync(new AskJoobyBenchmarkAskResult
            {
                AskJoobyBenchmarkInstanceId = instanceId,
                AskId = askId,
                CapabilityId = "test.capability",
                AreaId = area,
                Repeat = repeat,
                Passed = passed,
                ErrorKindId = errorKind,
                ExpectedToolsTotal = expectedTotal,
                ExpectedToolsCalled = expectedCalled,
                ToolCalls = toolCalls,
                FailedToolCalls = failedCalls,
                InputTokens = 100,
                OutputTokens = 50,
                DurationMs = durationMs,
                CreatedDate = DateTime.UtcNow
            });
        }

        [Fact]
        public async Task KnownRowsGiveTheExpectedFiguresAndErroredRowsAreExcludedAsync()
        {
            var id = await NewInstanceAsync();
            await AddAskAsync(id, "T-1", 1, 1, 1, 0, 2, 2, 2, 0, 1000);
            await AddAskAsync(id, "T-1", 1, 2, 0, 0, 2, 1, 4, 1, 3000);
            await AddAskAsync(id, "T-2", 1, 1, 1, 0, 2, 2, 3, 0, 2000);
            await AddAskAsync(id, "T-3", 2, 1, 0, 0, 2, 0, 1, 0, 4000);
            await AddAskAsync(id, "T-4", 2, 1, 0, 1, 2, 0, 0, 0, 9000);
            await using var dbContext = fx.GetDbContext();

            var summary = await new GetAskJoobyBenchmarkSummaryQuery(dbContext, id).ExecuteAsync();

            summary.Overall.Should().NotBeNull();
            summary.Overall!.Asks.Should().Be(4);
            summary.Overall.Passed.Should().Be(2);
            summary.Overall.PassRate.Should().BeApproximately(0.5, 1e-9);
            summary.Overall.ToolRecall.Should().BeApproximately(5d / 8d, 1e-9);
            summary.Overall.WastedCallsPerAsk.Should().BeApproximately(1.5, 1e-9);
            summary.Overall.DurationP50Ms.Should().BeApproximately(2500, 1e-9);
            summary.Overall.FlakeRate.Should().BeApproximately(1d, 1e-9);
            summary.Areas.Should().HaveCount(2);
            summary.Areas.Single(s => s.AreaId == 1).Asks.Should().Be(3);
            summary.ErroredByKind.Should().ContainSingle(s => s.ErrorKindId == 1 && s.Count == 1);
        }

        [Fact]
        public async Task AnInstanceWithNoRowsGivesNoFiguresAndDoesNotThrowAsync()
        {
            var id = await NewInstanceAsync();
            await using var dbContext = fx.GetDbContext();

            var summary = await new GetAskJoobyBenchmarkSummaryQuery(dbContext, id).ExecuteAsync();

            summary.Areas.Should().BeEmpty();
            summary.ErroredByKind.Should().BeEmpty();
            summary.Overall.Should().BeNull();
        }

        [Fact]
        public async Task ComparisonCarriesTheProfileAndTheLatestSucceededCompatibilityRunAsync()
        {
            var benchmark = await NewInstanceAsync();
            var compatibility = await NewInstanceAsync(AskJoobyBenchmarkKind.Compatibility);
            await AddAskAsync(benchmark, "T-1", 1, 1, 1, 0, 1, 1, 1, 0, 1000);
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.InsertWithInt64IdentityAsync(new AskJoobyBenchmarkProbeResult
                {
                    AskJoobyBenchmarkInstanceId = compatibility,
                    ProbeId = 4,
                    OutcomeId = 3,
                    Blocking = 1,
                    CreatedDate = DateTime.UtcNow
                });
            }

            await using var context = fx.GetDbContext();

            var comparison = await new GetAskJoobyBenchmarkComparisonQuery(context, [benchmark]).ExecuteAsync();

            var row = comparison.Rows.Should().ContainSingle().Subject;
            row.MemoryTierId.Should().Be((int)AskJoobyModelMemoryTier.Gpu16);
            row.Passed.Should().Be(1);
            row.CompatibilityInstanceId.Should().Be(compatibility);
            row.BlockingFailures.Should().Be(1);
        }

        [Fact]
        public async Task ComparisonOfNoInstancesIsEmptyAsync()
        {
            await using var dbContext = fx.GetDbContext();

            (await new GetAskJoobyBenchmarkComparisonQuery(dbContext, []).ExecuteAsync()).Rows.Should().BeEmpty();
        }
    }
}