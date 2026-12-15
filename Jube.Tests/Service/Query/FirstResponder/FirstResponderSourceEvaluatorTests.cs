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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Service.Query.FirstResponder
{
    [Trait("Category", "Unit")]
    public sealed class FirstResponderSourceEvaluatorTests
    {
        private static readonly FirstResponderWindow window = new(DateTime.UtcNow.AddMinutes(-15), DateTime.UtcNow);

        private static readonly FirstResponderSourceEvaluator evaluator = new(TestLog.NoOp);

        private static readonly FirstResponderCheck known = FirstResponderCatalogue.All.First(f =>
            f.Comparison == FirstResponderComparison.Above && !FirstResponderSourceChecks.IsFailedKey(f.Key));

        [Fact]
        public async Task EveryCheckObservedIsReturnedWhetherItMatchedOrNotAsync()
        {
            var outcome = await evaluator.EvaluateAsync(new FixedCheckSource(2), null!, window,
                FirstResponderThresholdSet.Empty, TimeSpan.FromSeconds(5), "a test", CancellationToken.None);

            outcome.Failed.Should().BeFalse();
            outcome.TimedOut.Should().BeFalse();
            outcome.Evaluations.Should().HaveCount(3);
            outcome.Evaluations.Count(c => c.Matched).Should().Be(2);
            outcome.Evaluations.Single(s => s.Observation.Subject == "quiet").Matched.Should().BeFalse();
            outcome.Evaluations.Should().OnlyContain(o => o.Threshold.Source == FirstResponderThresholdSource.Default);
        }

        [Fact]
        public async Task AnObservationForACheckTheSourceDoesNotDeclareIsSkippedAsync()
        {
            var outcome = await evaluator.EvaluateAsync(new FixedCheckSource(1, "Unknown.Key"), null!, window,
                FirstResponderThresholdSet.Empty, TimeSpan.FromSeconds(5), "a test", CancellationToken.None);

            outcome.Evaluations.Should().BeEmpty();
        }

        [Fact]
        public async Task ASourceThatThrowsYieldsItsFailedCheckMatchedWithoutTimingOutAsync()
        {
            var outcome = await evaluator.EvaluateAsync(new ThrowingCheckSource(), null!, window,
                FirstResponderThresholdSet.Empty, TimeSpan.FromSeconds(5), "a test", CancellationToken.None);

            outcome.Failed.Should().BeTrue();
            outcome.TimedOut.Should().BeFalse();
            outcome.Evaluations.Should().ContainSingle()
                .Which.Should().Match<FirstResponderEvaluation>(m => m.Check.Key == "Throwing.Failed" && m.Matched);
        }

        [Fact]
        public async Task ASourceThatOutrunsItsTimeoutFailsAsTimedOutAsync()
        {
            var outcome = await evaluator.EvaluateAsync(new SlowCheckSource(), null!, window,
                FirstResponderThresholdSet.Empty, TimeSpan.FromMilliseconds(50), "a test", CancellationToken.None);

            outcome.Failed.Should().BeTrue();
            outcome.TimedOut.Should().BeTrue();
            outcome.Evaluations.Should().ContainSingle().Which.Check.Key.Should().Be("Slow.Failed");
        }

        [Fact]
        public async Task CancellationByTheCallerIsNotTreatedAsAFailedSourceAsync()
        {
            using var stopping = new CancellationTokenSource();

            // ReSharper disable once AccessToDisposedClosure
            var act = () => evaluator.EvaluateAsync(new CancellingCheckSource(stopping), null!, window,
                // ReSharper disable once AccessToDisposedClosure
                FirstResponderThresholdSet.Empty, TimeSpan.FromSeconds(5), "a test", stopping.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task AnOverrideDecidesTheMatchAndAMutedCheckNeverMatchesAsync()
        {
            var value = known.DefaultThreshold + 1;
            var raised =
                new FirstResponderThresholdSet([new FirstResponderThresholdOverride(known.Key, value + 1, true)]);
            var muted = new FirstResponderThresholdSet([new FirstResponderThresholdOverride(known.Key, null, false)]);

            var byDefault = await evaluator.EvaluateAsync(new KnownCheckSource(known, value), null!, window,
                FirstResponderThresholdSet.Empty, TimeSpan.FromSeconds(5), "a test", CancellationToken.None);
            var byOverride = await evaluator.EvaluateAsync(new KnownCheckSource(known, value), null!, window,
                raised, TimeSpan.FromSeconds(5), "a test", CancellationToken.None);
            var byMute = await evaluator.EvaluateAsync(new KnownCheckSource(known, value), null!, window,
                muted, TimeSpan.FromSeconds(5), "a test", CancellationToken.None);

            byDefault.Evaluations.Single().Matched.Should().BeTrue();
            byOverride.Evaluations.Single().Matched.Should().BeFalse();
            byOverride.Evaluations.Single().Threshold.Source.Should().Be(FirstResponderThresholdSource.Override);
            byMute.Evaluations.Single().Matched.Should().BeFalse();
            byMute.Evaluations.Single().Threshold.Active.Should().BeFalse();
        }
    }
}