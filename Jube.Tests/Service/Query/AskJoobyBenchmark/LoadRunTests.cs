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
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class LoadRunTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly BenchmarkLimits limits = new(300, 6000000, 3, 400000, 40, 300, 60, 3, 20, 20, 0.8);

        private readonly string prefix = $"{DatabaseFixture.Prefix}Lr{Guid.NewGuid():N}"[..26];
        private int profileId;

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var profile = await new AskJoobyModelProfileRepository(dbContext, "test").InsertAsync(
                new AskJoobyModelProfile
                {
                    Name = prefix, Endpoint = "https://models.invalid:8443/v1", Model = "a-model",
                    ThinkingDialectId = 1, ThinkingEffort = 1, MemoryTierId = 3, ThirdParty = 1, Active = 1,
                    InputPricePerMillion = 1, OutputPricePerMillion = 2
                });

            profileId = profile.Id;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var instances = await dbContext.AskJoobyBenchmarkInstance.Where(w => w.AskJoobyModelProfileId == profileId)
                .Select(s => s.Id).ToListAsync();

            await dbContext.AskJoobyBenchmarkLoadResult.Where(w => instances.Contains(w.AskJoobyBenchmarkInstanceId))
                .DeleteAsync();
            await dbContext.AskJoobyBenchmarkInstance.Where(w => instances.Contains(w.Id)).DeleteAsync();
            await dbContext.AskJoobyModelProfile.Where(w => w.Id == profileId).DeleteAsync();
        }

        private async Task<AskJoobyBenchmarkInstance> RunningInstanceAsync(short maxConcurrency,
            long maxTokens = 1000000)
        {
            await using var dbContext = fx.GetDbContext();

            var instance = await new AskJoobyBenchmarkInstanceRepository(dbContext).InsertAsync(
                new AskJoobyBenchmarkInstance
                {
                    AskJoobyModelProfileId = profileId, KindId = 3, Model = "a-model", EndpointHost = "models.invalid",
                    ThinkingDialectId = 1, Repeats = 1, AreaIds = string.Empty, AskIds = string.Empty, MaxAsks = 1,
                    MaxTokens = maxTokens, LoadMaxConcurrency = maxConcurrency, LoadPromptTokens = 1000,
                    EgressConfirmedUser = "u", EgressConfirmedDate = DateTime.UtcNow
                }, "u");

            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == instance.Id)
                .Set(s => s.StatusId, (short)2).UpdateAsync();

            return instance;
        }

        private async Task<List<AskJoobyBenchmarkLoadResult>> RowsAsync(long instanceId)
        {
            await using var dbContext = fx.GetDbContext();

            return await new AskJoobyBenchmarkLoadResultRepository(dbContext).GetByInstanceAsync(instanceId);
        }

        private LoadRun Run(IChatClient client)
        {
            var services = new BenchmarkRunServices(fx.ConnectionString, TestLog.NoOp,
                TestDynamicEnvironment.Create(), localizers, new NullServiceChangeBus(), null, null,
                limits);

            return new LoadRun(services, client);
        }

        [Theory]
        [InlineData(1, new[] { 1 })]
        [InlineData(6, new[] { 1, 4, 6 })]
        [InlineData(16, new[] { 1, 4, 8, 16 })]
        [InlineData(64, new[] { 1, 4, 8, 16, 32, 64 })]
        public void TheLevelsStepUpToTheRequestedMaximum(int maximum, int[] expected)
        {
            LoadRun.Levels(maximum).Should().Equal(expected);
        }

        [Fact]
        public async Task EveryLevelIsRecordedWithNoMoreInFlightThanItsConcurrencyAsync()
        {
            var instance = await RunningInstanceAsync(4);
            var client = new ScriptedLoadClient(false);

            var outcome = await Run(client).RunAsync(instance, CancellationToken.None);

            outcome.Status.Should().Be(AskJoobyBenchmarkStatus.Succeeded);
            client.Peak.Should().Be(4);

            var rows = await RowsAsync(instance.Id);

            rows.Select(s => (int)s.Concurrency).Should().Equal(1, 4);
            rows.Select(s => s.Requests).Should().Equal(4, 8);
            rows.Should().OnlyContain(w => w.Errored == 0 && w.InputTokens == w.Requests * 1000L
                                                          && w.OutputTokens == w.Requests * 10L);
        }

        [Fact]
        public async Task ALevelWithNoAnswerStopsTheSweepAsEndpointUnavailableAsync()
        {
            var instance = await RunningInstanceAsync(8);

            var outcome = await Run(new ScriptedLoadClient(true)).RunAsync(instance, CancellationToken.None);

            outcome.StopCause.Should().Be(AskJoobyBenchmarkStopCause.EndpointUnavailable);
            (await RowsAsync(instance.Id)).Should().ContainSingle().Which.Errored.Should().Be(4);
        }

        [Fact]
        public async Task AResumedSweepRefreshesItsCountsAndSendsNoLevelTwiceAsync()
        {
            var instance = await RunningInstanceAsync(4);
            await Run(new ScriptedLoadClient(false)).RunAsync(instance, CancellationToken.None);

            await using var dbContext = fx.GetDbContext();
            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == instance.Id)
                .Set(s => s.AsksDone, 0).Set(s => s.InputTokens, 0L).UpdateAsync();

            var client = new ScriptedLoadClient(false);
            var outcome = await Run(client).RunAsync(instance, CancellationToken.None);

            outcome.StopCause.Should().Be(AskJoobyBenchmarkStopCause.Completed);
            client.Peak.Should().Be(0);
            (await RowsAsync(instance.Id)).Should().HaveCount(2);

            var reloaded = await dbContext.AskJoobyBenchmarkInstance.FirstAsync(f => f.Id == instance.Id);

            reloaded.AsksDone.Should().Be(12);
            reloaded.InputTokens.Should().Be(12000);
        }

        [Fact]
        public async Task AResumedSweepDoesNotPassALevelThatGotNoAnswerAsync()
        {
            var instance = await RunningInstanceAsync(8);
            await Run(new ScriptedLoadClient(true)).RunAsync(instance, CancellationToken.None);

            var client = new ScriptedLoadClient(false);
            var outcome = await Run(client).RunAsync(instance, CancellationToken.None);

            outcome.StopCause.Should().Be(AskJoobyBenchmarkStopCause.EndpointUnavailable);
            client.Peak.Should().Be(0);
            (await RowsAsync(instance.Id)).Should().ContainSingle();
        }

        [Fact]
        public async Task TheTokenBudgetStopsTheSweepBeforeTheNextLevelAsync()
        {
            var instance = await RunningInstanceAsync(8, 1);

            var outcome = await Run(new ScriptedLoadClient(false)).RunAsync(instance, CancellationToken.None);

            outcome.StopCause.Should().Be(AskJoobyBenchmarkStopCause.BudgetExhausted);
            (await RowsAsync(instance.Id)).Should().ContainSingle();
        }
    }
}