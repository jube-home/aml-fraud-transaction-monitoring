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

using System.Linq;
using FluentAssertions;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Unit")]
    public sealed class BenchmarkViabilityScoreTests
    {
        private static BenchmarkViabilityInput Input(int asks = 100, int passed = 80, double? recall = 0.9,
            double wasted = 0.5, int writes = 0, double tokens = 1000, double? p50 = 2000, double? flake = 0.05,
            int errored = 0, bool complete = true, params string[] gate)
        {
            return new BenchmarkViabilityInput(asks, passed, recall, wasted, writes, tokens, p50, flake, errored, gate,
                complete);
        }

        [Fact]
        public void TheWeightsSumToOneHundredAndAreVersionTwo()
        {
            BenchmarkViabilityWeights.Total.Should().Be(100);
            BenchmarkViabilityWeights.Version.Should().Be(2);
            BenchmarkViabilityWeights.ToolRecall.Should().Be(50);
        }

        [Fact]
        public void ABlockingProbeFailureScoresZeroAndNamesTheProbe()
        {
            var result = BenchmarkViabilityScore.Score(Input(gate: "ToolCallValidJson"), Input());

            result.Score.Should().Be(0);
            result.GateFailures.Should().Equal("ToolCallValidJson");
            result.NoBaseline.Should().BeFalse();
        }

        [Fact]
        public void TheGateAppliesEvenWithoutABaseline()
        {
            BenchmarkViabilityScore.Score(Input(gate: "ContextWindow"), null).Score.Should().Be(0);
        }

        [Fact]
        public void NoBaselineGivesNoScoreRatherThanAMadeUpNumber()
        {
            var result = BenchmarkViabilityScore.Score(Input(), null);

            result.Score.Should().BeNull();
            result.NoBaseline.Should().BeTrue();
        }

        [Fact]
        public void ABaselineWithNoRecallFallsBackToAbsoluteValuesAndIsFlaggedWeak()
        {
            var result = BenchmarkViabilityScore.Score(Input(recall: 0.4), Input(recall: 0));

            result.NoBaseline.Should().BeFalse();
            result.BaselineWeak.Should().BeTrue();
            result.Score.Should().NotBeNull();
            result.Components.Single(s => s.Name == BenchmarkViabilityWeights.ToolRecallName).Value.Should().Be(40);
            result.Components.Select(s => s.Name).Should().NotContain(BenchmarkViabilityWeights.EfficiencyName)
                .And.NotContain(BenchmarkViabilityWeights.LatencyName);
        }

        [Fact]
        public void APartialBaselineIsTreatedAsWeakEvenWithRecall()
        {
            var result = BenchmarkViabilityScore.Score(Input(recall: 0.4), Input(recall: 0.1, complete: false));

            result.BaselineWeak.Should().BeTrue();
            result.Components.Single(s => s.Name == BenchmarkViabilityWeights.ToolRecallName).Value.Should().Be(40);
        }

        [Fact]
        public void AHealthyCompleteBaselineIsNotFlaggedWeak()
        {
            BenchmarkViabilityScore.Score(Input(), Input()).BaselineWeak.Should().BeFalse();
        }

        [Fact]
        public void APartialCandidateIsFlaggedPartial()
        {
            BenchmarkViabilityScore.Score(Input(complete: false), Input()).Partial.Should().BeTrue();
            BenchmarkViabilityScore.Score(Input(), Input()).Partial.Should().BeFalse();
        }

        [Fact]
        public void TheBaselineAgainstItselfScoresOneHundred()
        {
            BenchmarkViabilityScore.Score(Input(), Input()).Score.Should().Be(100);
        }

        [Fact]
        public void ACandidateBetterThanTheBaselineIsClampedAtOneHundred()
        {
            var result = BenchmarkViabilityScore.Score(
                Input(recall: 1, wasted: 0, tokens: 10, p50: 1, flake: 0), Input());

            result.Score.Should().Be(100);
            result.Components.Should().OnlyContain(o => o.Value <= 100);
        }

        [Fact]
        public void HalfTheToolRecallOfTheBaselineHalvesTheRecallComponent()
        {
            var result = BenchmarkViabilityScore.Score(Input(recall: 0.45), Input());

            result.Components.Single(s => s.Name == BenchmarkViabilityWeights.ToolRecallName).Value.Should().Be(50);
            result.Score.Should().BeLessThan(75);
        }

        [Fact]
        public void AnUnexpectedWriteCallLowersToolCorrectness()
        {
            var result = BenchmarkViabilityScore.Score(Input(writes: 1), Input());

            result.Components.Single(s => s.Name == BenchmarkViabilityWeights.ToolCorrectnessName).Value
                .Should().BeLessThan(100);
        }

        [Fact]
        public void ProviderErrorsAreCountedAsNotDataInReliability()
        {
            var result = BenchmarkViabilityScore.Score(Input(errored: 100), Input());

            result.Components.Single(s => s.Name == BenchmarkViabilityWeights.ReliabilityName).Value
                .Should().BeLessThan(60);
        }

        [Fact]
        public void MoreTokensThanTheBaselineLowersEfficiency()
        {
            var result = BenchmarkViabilityScore.Score(Input(tokens: 4000), Input());

            result.Components.Single(s => s.Name == BenchmarkViabilityWeights.EfficiencyName).Value
                .Should().BeLessThan(100);
        }

        [Fact]
        public void ASlowerMedianLowersLatencyAndAMissingMedianDropsTheComponent()
        {
            BenchmarkViabilityScore.Score(Input(p50: 4000), Input()).Components
                .Single(s => s.Name == BenchmarkViabilityWeights.LatencyName).Value.Should().Be(50);

            BenchmarkViabilityScore.Score(Input(p50: null), Input()).Components
                .Should().NotContain(c => c.Name == BenchmarkViabilityWeights.LatencyName);
        }

        [Fact]
        public void EmptyInputScoresZeroRecallNotAnError()
        {
            var result = BenchmarkViabilityScore.Score(Input(asks: 0, passed: 0), Input());

            result.Score.Should().NotBeNull();
            result.TooFewAsks.Should().BeTrue();
            result.Components.Single(s => s.Name == BenchmarkViabilityWeights.ToolRecallName).Value.Should().Be(0);
        }

        [Fact]
        public void TooFewAsksIsFlaggedAndEnoughAsksIsNot()
        {
            BenchmarkViabilityScore.Score(Input(asks: 10, passed: 8), Input()).TooFewAsks.Should().BeTrue();
            BenchmarkViabilityScore.Score(Input(asks: BenchmarkViabilityWeights.MinimumAsks,
                passed: 16), Input()).TooFewAsks.Should().BeFalse();
        }

        [Fact]
        public void TheBandContainsTheScoreAndShrinksAsAsksGrow()
        {
            var small = BenchmarkViabilityScore.Score(Input(asks: 20, passed: 16), Input());
            var large = BenchmarkViabilityScore.Score(Input(asks: 2000, passed: 1600), Input());

            small.Low.Should().BeLessThanOrEqualTo(small.Score!.Value);
            small.High.Should().BeGreaterThanOrEqualTo(small.Score.Value);
            (large.High!.Value - large.Low!.Value).Should().BeLessThan(small.High!.Value - small.Low!.Value);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(0, 10)]
        [InlineData(10, 10)]
        public void WilsonStaysWithinZeroAndOne(int successes, int trials)
        {
            var (low, high) = BenchmarkViabilityScore.Wilson(successes, trials);

            low.Should().BeInRange(0, 1);
            high.Should().BeInRange(0, 1);
            low.Should().BeLessThanOrEqualTo(high);
        }

        [Fact]
        public void TheResultCarriesTheWeightsVersion()
        {
            BenchmarkViabilityScore.Score(Input(), Input()).Version.Should().Be(BenchmarkViabilityWeights.Version);
        }
    }
}