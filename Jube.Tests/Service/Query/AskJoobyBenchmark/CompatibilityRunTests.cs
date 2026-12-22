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
using Jube.Service.Query.AskJoobyBenchmark.Probes.Interfaces;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CompatibilityRunTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly BenchmarkLimits limits = new(300, 6000000, 3, 400000, 40, 300, 60, 3, 20, 20, 0.8);

        private readonly string prefix = $"{DatabaseFixture.Prefix}Cr{Guid.NewGuid():N}"[..26];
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

            await dbContext.AskJoobyBenchmarkProbeResult.Where(w => instances.Contains(w.AskJoobyBenchmarkInstanceId))
                .DeleteAsync();
            await dbContext.AskJoobyBenchmarkInstance.Where(w => instances.Contains(w.Id)).DeleteAsync();
            await dbContext.AskJoobyModelProfile.Where(w => w.Id == profileId).DeleteAsync();
        }

        private async Task<AskJoobyBenchmarkInstance> RunningInstanceAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var instance = await new AskJoobyBenchmarkInstanceRepository(dbContext).InsertAsync(
                new AskJoobyBenchmarkInstance
                {
                    AskJoobyModelProfileId = profileId, KindId = 1, Model = "a-model", EndpointHost = "models.invalid",
                    ThinkingDialectId = 1, Repeats = 1, AreaIds = string.Empty, AskIds = string.Empty, MaxAsks = 1,
                    MaxTokens = 1, EgressConfirmedUser = "u", EgressConfirmedDate = DateTime.UtcNow
                }, "u");

            await dbContext.AskJoobyBenchmarkInstance.Where(w => w.Id == instance.Id)
                .Set(s => s.StatusId, (short)2).UpdateAsync();

            return instance;
        }

        private async Task<List<AskJoobyBenchmarkProbeResult>> RowsAsync(long instanceId)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.AskJoobyBenchmarkProbeResult
                .Where(w => w.AskJoobyBenchmarkInstanceId == instanceId).OrderBy(o => o.ProbeId).ToListAsync();
        }

        private CompatibilityRun Run(params ICompatibilityProbe[] probes)
        {
            var services = new BenchmarkRunServices(fx.ConnectionString, TestLog.NoOp,
                TestDynamicEnvironment.Create(), localizers, new NullServiceChangeBus(), null, null,
                limits);

            return new CompatibilityRun(services, null!, probes, [], string.Empty, string.Empty);
        }

        [Fact]
        public async Task EveryProbeIsRecordedAndARunOfPassingProbesSucceedsAsync()
        {
            var instance = await RunningInstanceAsync();

            var outcome = await Run(
                new ScriptedProbe(AskJoobyCompatibilityProbe.EndpointReachable, true, AskJoobyProbeOutcome.Passed),
                new ScriptedProbe(AskJoobyCompatibilityProbe.Streaming, false, AskJoobyProbeOutcome.Warning)
            ).RunAsync(instance, null, CancellationToken.None);

            outcome.Status.Should().Be(AskJoobyBenchmarkStatus.Succeeded);
            outcome.StopCause.Should().Be(AskJoobyBenchmarkStopCause.Completed);

            var rows = await RowsAsync(instance.Id);

            rows.Select(s => s.OutcomeId).Should()
                .Equal((short)AskJoobyProbeOutcome.Passed, (short)AskJoobyProbeOutcome.Warning);
            rows[0].Blocking.Should().Be(1);
            rows[1].Blocking.Should().Be(0);
        }

        [Fact]
        public async Task AnUnreachableEndpointSkipsEveryProbeAfterItAsync()
        {
            var instance = await RunningInstanceAsync();

            await Run(
                new ScriptedProbe(AskJoobyCompatibilityProbe.EndpointReachable, true, AskJoobyProbeOutcome.Failed),
                new ScriptedProbe(AskJoobyCompatibilityProbe.Streaming, false, AskJoobyProbeOutcome.Passed),
                new ScriptedProbe(AskJoobyCompatibilityProbe.ToolCallValidJson, true, AskJoobyProbeOutcome.Passed)
            ).RunAsync(instance, null, CancellationToken.None);

            var rows = await RowsAsync(instance.Id);

            rows.Select(s => s.OutcomeId).Should().Equal((short)AskJoobyProbeOutcome.Failed,
                (short)AskJoobyProbeOutcome.Skipped, (short)AskJoobyProbeOutcome.Skipped);
        }

        [Fact]
        public async Task ConsecutiveErroredProbesStopTheRunAsEndpointUnavailableAsync()
        {
            var instance = await RunningInstanceAsync();

            var outcome = await Run(
                new ScriptedProbe(AskJoobyCompatibilityProbe.EndpointReachable, true, AskJoobyProbeOutcome.Passed),
                new ScriptedProbe(AskJoobyCompatibilityProbe.Streaming, false, AskJoobyProbeOutcome.Errored),
                new ScriptedProbe(AskJoobyCompatibilityProbe.ToolCallValidJson, true, AskJoobyProbeOutcome.Errored),
                new ScriptedProbe(AskJoobyCompatibilityProbe.ToolCallStreaming, false, AskJoobyProbeOutcome.Errored),
                new ScriptedProbe(AskJoobyCompatibilityProbe.MultipleToolCalls, false, AskJoobyProbeOutcome.Passed)
            ).RunAsync(instance, null, CancellationToken.None);

            outcome.Status.Should().Be(AskJoobyBenchmarkStatus.Failed);
            outcome.StopCause.Should().Be(AskJoobyBenchmarkStopCause.EndpointUnavailable);
            (await RowsAsync(instance.Id)).Should().HaveCount(4);
        }

        [Fact]
        public async Task AResumedRunCountsTheErrorsItAlreadyRecordedTowardsTheStopAsync()
        {
            var instance = await RunningInstanceAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                var rows = new AskJoobyBenchmarkProbeResultRepository(dbContext);

                foreach (var probe in new[]
                         {
                             AskJoobyCompatibilityProbe.Streaming, AskJoobyCompatibilityProbe.ToolCallValidJson,
                             AskJoobyCompatibilityProbe.ToolCallStreaming
                         })
                {
                    await rows.InsertAsync(new AskJoobyBenchmarkProbeResult
                    {
                        AskJoobyBenchmarkInstanceId = instance.Id, ProbeId = (short)probe,
                        OutcomeId = (short)AskJoobyProbeOutcome.Errored
                    });
                }
            }

            var outcome = await Run(
                new ScriptedProbe(AskJoobyCompatibilityProbe.MultipleToolCalls, false, AskJoobyProbeOutcome.Passed)
            ).RunAsync(instance, null, CancellationToken.None);

            outcome.StopCause.Should().Be(AskJoobyBenchmarkStopCause.EndpointUnavailable);
            (await RowsAsync(instance.Id)).Should().HaveCount(3);
        }

        [Fact]
        public async Task ACancelledTokenAbortsTheRunBeforeAnyProbeIsRecordedAsync()
        {
            var instance = await RunningInstanceAsync();
            using var source = new CancellationTokenSource();
            await source.CancelAsync();

            var act = () => Run(
                new ScriptedProbe(AskJoobyCompatibilityProbe.EndpointReachable, true, AskJoobyProbeOutcome.Passed)
                // ReSharper disable once AccessToDisposedClosure
            ).RunAsync(instance, null, source.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
            (await RowsAsync(instance.Id)).Should().BeEmpty();
        }

        private sealed class ScriptedProbe(AskJoobyCompatibilityProbe id, bool blocking, AskJoobyProbeOutcome outcome)
            : ICompatibilityProbe
        {
            public AskJoobyCompatibilityProbe Id => id;

            public bool Blocking => blocking;

            public Task<ProbeResult> RunAsync(ProbeContext context, CancellationToken token)
            {
                return Task.FromResult(new ProbeResult(outcome));
            }
        }
    }
}