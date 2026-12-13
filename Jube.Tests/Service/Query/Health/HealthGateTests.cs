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
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Query.Health;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.Health;
using Jube.Service.Query.Health.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Service.Query.FirstResponder;
using LinqToDB;
using Xunit;

namespace Jube.Test.Service.Query.Health
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class HealthGateTests(DatabaseFixture fx)
    {
        private const string OverriddenKey = "Runtime.LockContentionsPerSecond";

        private static readonly HealthOptions uncached = HealthOptions.Default with { Cache = TimeSpan.Zero };

        private HealthGate Gate(IReadOnlyList<IFirstResponderCheckSource> sources, HealthOptions? options = null)
        {
            return new HealthGate(options ?? uncached, fx.GetDbContext, TestLog.NoOp, CancellationToken.None,
                sources);
        }

        private static HealthCheckDto Row(HealthDto result, string check)
        {
            return result.Checks.Should().ContainSingle(c => c.Check == check).Subject;
        }

        [Fact]
        public async Task EveryCheckIsReportedWithItsStatusAndOnlyABreachedAlertSetsBreachAsync()
        {
            using var gate = Gate([
                new ProbeCheckSource("Breaching"),
                new ProbeCheckSource("Noted", severity: FirstResponderSeverity.Note),
                new ProbeCheckSource("Quiet", 0)
            ]);

            var result = (await gate.EvaluateAsync(5, [], CancellationToken.None))!;

            result.Breach.Should().BeTrue();
            result.Cached.Should().BeFalse();
            result.AlertsBreached.Should().Be(1);
            result.NotesBreached.Should().Be(1);
            result.ChecksEvaluated.Should().Be(3);
            result.Checks.Should().HaveCount(6);
            result.Checks.Should().NotContain(c => c.Check.EndsWith(".Failed"));
            result.CatalogueHash.Should().Be(FirstResponderCatalogue.Hash);
            (result.WindowToDate - result.WindowFromDate).Should().Be(TimeSpan.FromMinutes(5));

            Row(result, "Breaching.Value").StatusId.Should().Be((int)HealthCheckStatus.Breached);
            Row(result, "Breaching.Value").Subject.Should().Be("probe");
            Row(result, "Breaching.Silent").StatusId.Should().Be((int)HealthCheckStatus.NoData);
            Row(result, "Breaching.Silent").Value.Should().BeNull();
            Row(result, "Noted.Value").Breached.Should().BeTrue();
            Row(result, "Quiet.Value").StatusId.Should().Be((int)HealthCheckStatus.Ok);

            using var notesOnly = Gate([
                new ProbeCheckSource("Noted", severity: FirstResponderSeverity.Note),
                new ProbeCheckSource("Quiet", 0)
            ]);

            var quiet = (await notesOnly.EvaluateAsync(5, [], CancellationToken.None))!;

            quiet.Breach.Should().BeFalse();
            quiet.NotesBreached.Should().Be(1);
        }

        [Fact]
        public async Task AFailedOrTimedOutSourceIsReportedAndNeverABreachAsync()
        {
            using var gate = Gate([
                new ProbeCheckSource("Broken", throws: true),
                new ProbeCheckSource("Stuck", delay: Timeout.InfiniteTimeSpan),
                new ProbeCheckSource("Quiet", 0)
            ], uncached with { SourceTimeout = TimeSpan.FromMilliseconds(300) });

            var result = (await gate.EvaluateAsync(5, [], CancellationToken.None))!;

            result.Breach.Should().BeFalse();
            result.SourcesErrored.Should().Be(1);
            result.SourcesTimedOut.Should().Be(1);

            result.Checks.Where(w => w.Check.StartsWith("Broken.")).Should().HaveCount(2).And
                .OnlyContain(c => c.Errored && !c.Timeout && !c.Breached && c.Value == null
                                  && c.StatusId == (int)HealthCheckStatus.Errored);

            result.Checks.Where(w => w.Check.StartsWith("Stuck.")).Should().HaveCount(2).And
                .OnlyContain(c => c.Timeout && !c.Errored && !c.Breached
                                  && c.StatusId == (int)HealthCheckStatus.TimedOut);

            Row(result, "Quiet.Value").StatusId.Should().Be((int)HealthCheckStatus.Ok);
        }

        [Fact]
        public async Task TheOverallDeadlineReportsTheSourcesStillRunningAsTimedOutAndAnswersAnywayAsync()
        {
            using var gate = Gate([
                new ProbeCheckSource("Stuck", delay: Timeout.InfiniteTimeSpan),
                new ProbeCheckSource("Quiet", 0)
            ], uncached with { Timeout = TimeSpan.FromMilliseconds(500) });

            var result = (await gate.EvaluateAsync(5, [], CancellationToken.None))!;

            result.SourcesTimedOut.Should().Be(1);
            Row(result, "Stuck.Value").Timeout.Should().BeTrue();
            Row(result, "Quiet.Value").StatusId.Should().Be((int)HealthCheckStatus.Ok);
        }

        [Fact]
        public async Task NoMoreSourcesRunAtOnceThanThereAreSlotsAsync()
        {
            var counter = new ProbeCounter();

            var probes = Enumerable.Range(1, 6)
                .Select(i => new ProbeCheckSource($"Slot{i}", 0, TimeSpan.FromMilliseconds(150), counter: counter))
                .ToList();

            using var gate = Gate(probes, uncached with { MaxConcurrentSources = 2 });

            var result = (await gate.EvaluateAsync(5, [], CancellationToken.None))!;

            counter.Peak.Should().BeInRange(1, 2);
            result.ChecksEvaluated.Should().Be(6);
            result.Checks.Select(s => s.Check).Where(w => w.EndsWith(".Value")).Should()
                .Equal(probes.Select(s => $"{s.Name}.Value"));
        }

        [Fact]
        public async Task IdenticalRequestsInFlightShareOneEvaluationAsync()
        {
            var probe = new ProbeCheckSource("Shared", delay: TimeSpan.FromMilliseconds(400));
            using var gate = Gate([probe]);

            var results = await Task.WhenAll(gate.EvaluateAsync(5, [], CancellationToken.None),
                gate.EvaluateAsync(5, [], CancellationToken.None));

            probe.Calls.Should().Be(1);
            results[0]!.EvaluatedDate.Should().Be(results[1]!.EvaluatedDate);
        }

        [Fact]
        public async Task AFinishedEvaluationIsReusedWhileCachedAndNeverWhenTheCacheIsOffAsync()
        {
            var cachedProbe = new ProbeCheckSource("Cached");
            using var cached = Gate([cachedProbe], uncached with { Cache = TimeSpan.FromMinutes(1) });

            (await cached.EvaluateAsync(5, [], CancellationToken.None))!.Cached.Should().BeFalse();
            (await cached.EvaluateAsync(5, [], CancellationToken.None))!.Cached.Should().BeTrue();
            (await cached.EvaluateAsync(6, [], CancellationToken.None))!.Cached.Should().BeFalse();
            cachedProbe.Calls.Should().Be(2);

            var freshProbe = new ProbeCheckSource("Fresh");
            using var fresh = Gate([freshProbe]);

            await fresh.EvaluateAsync(5, [], CancellationToken.None);
            (await fresh.EvaluateAsync(5, [], CancellationToken.None))!.Cached.Should().BeFalse();
            freshProbe.Calls.Should().Be(2);
        }

        [Fact]
        public async Task ADifferentRequestThatCannotEnterInTimeIsRefusedAsync()
        {
            using var gate = Gate([new ProbeCheckSource("Busy", delay: TimeSpan.FromSeconds(2))],
                uncached with { MaxConcurrentRequests = 1, GateWait = TimeSpan.FromMilliseconds(100) });

            var first = gate.EvaluateAsync(5, [], CancellationToken.None);

            await Task.Delay(100);

            (await gate.EvaluateAsync(10, [], CancellationToken.None)).Should().BeNull();
            (await first).Should().NotBeNull();
        }

        [Fact]
        public async Task OneWaiterGivingUpDoesNotCancelTheEvaluationForTheOthersAsync()
        {
            var probe = new ProbeCheckSource("Patient", delay: TimeSpan.FromMilliseconds(600));
            using var gate = Gate([probe]);
            using var impatient = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

            var patient = gate.EvaluateAsync(5, [], CancellationToken.None);
            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            // ReSharper disable once AccessToDisposedClosure
            var gaveUp = () => gate.EvaluateAsync(5, [], impatient.Token);

            await gaveUp.Should().ThrowAsync<OperationCanceledException>();
            (await patient)!.Checks.Should().Contain(c => c.Check == "Patient.Value");
            probe.Calls.Should().Be(1);
        }

        [Fact]
        public async Task AFamilyFilterReadsOnlyTheSourcesAndChecksOfThoseFamiliesAsync()
        {
            var runtime = new ProbeCheckSource("RuntimeProbe");
            var http = new ProbeCheckSource("HttpProbe", family: FirstResponderFamily.Http);
            using var gate = Gate([runtime, http]);

            var result = (await gate.EvaluateAsync(5, [(int)FirstResponderFamily.Http], CancellationToken.None))!;

            result.Checks.Should().OnlyContain(c => c.FamilyId == (int)FirstResponderFamily.Http);
            runtime.Calls.Should().Be(0);
            http.Calls.Should().Be(1);
        }

        [Fact]
        public async Task AnOverrideOrASwitchedOffCheckDecidesTheStatusAndBreachAsync()
        {
            FirstResponderCatalogue.TryGet(OverriddenKey, out var check).Should().BeTrue();
            check.Comparison.Should().Be(FirstResponderComparison.Above);

            var observed = check.DefaultThreshold + 10;

            try
            {
                using var gate = Gate([new KnownCheckSource(check, observed)]);

                (await gate.EvaluateAsync(5, [], CancellationToken.None))!.Breach.Should().BeTrue();

                await SetOverrideAsync(observed + 1, true);

                var raised = (await gate.EvaluateAsync(5, [], CancellationToken.None))!;

                raised.Breach.Should().BeFalse();
                raised.ThresholdHash.Should().NotBeNullOrEmpty();
                raised.ThresholdsUnavailable.Should().BeFalse();
                Row(raised, OverriddenKey).ThresholdSourceId.Should().Be((int)FirstResponderThresholdSource.Override);
                Row(raised, OverriddenKey).Threshold.Should().Be(observed + 1);

                await SetOverrideAsync(null, false);

                var muted = (await gate.EvaluateAsync(5, [], CancellationToken.None))!;

                muted.Breach.Should().BeFalse();
                Row(muted, OverriddenKey).StatusId.Should().Be((int)HealthCheckStatus.Muted);
            }
            finally
            {
                await using var dbContext = fx.GetDbContext();

                await dbContext.FirstResponderThresholdVersion.Where(w => w.Key == OverriddenKey).DeleteAsync();
                await dbContext.FirstResponderThreshold.Where(w => w.Key == OverriddenKey).DeleteAsync();
            }
        }

        private async Task SetOverrideAsync(double? value, bool active)
        {
            await using var dbContext = fx.GetDbContext();

            await new FirstResponderThresholdRepository(dbContext, fx.Seed.LandlordUser).SetAsync(OverriddenKey, value,
                active, string.Empty, FirstResponderThresholdAction.Set, null, null);
        }
    }
}