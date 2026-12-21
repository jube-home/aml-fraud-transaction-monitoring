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

using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public static class BenchmarkViabilityScore
    {
        public static BenchmarkViabilityResult Score(BenchmarkViabilityInput candidate,
            BenchmarkViabilityInput? baseline)
        {
            if (candidate.BlockingProbeFailures.Count > 0)
            {
                return new BenchmarkViabilityResult(0, 0, 0, false, false, candidate.BlockingProbeFailures, [],
                    BenchmarkViabilityWeights.Version);
            }

            if (baseline is null || baseline.Asks <= 0)
            {
                return new BenchmarkViabilityResult(null, null, null, true, false, [], [],
                    BenchmarkViabilityWeights.Version);
            }

            var weak = Rate(baseline) <= 0 || !baseline.Complete;
            var tooFew = candidate.Asks < BenchmarkViabilityWeights.MinimumAsks;
            var reference = weak ? 1 : Rate(baseline);
            var recallRatio = Clamp(Rate(candidate) / reference);
            var others = weak ? Absolute(candidate) : Others(candidate, baseline);
            List<BenchmarkViabilityComponent> components =
            [
                new(BenchmarkViabilityWeights.ToolRecallName, BenchmarkViabilityWeights.ToolRecall, recallRatio),
                .. others
            ];

            var (low, high) = Wilson((int)Math.Round(Rate(candidate) * candidate.Asks), candidate.Asks);
            var lowRatio = Clamp(low / reference);
            var highRatio = Clamp(high / reference);

            return new BenchmarkViabilityResult(Combine(components, recallRatio),
                Combine(components, lowRatio), Combine(components, highRatio), false, tooFew, [],
                [.. components.Select(s => s with { Value = Math.Round(s.Value * 100, 1) })],
                BenchmarkViabilityWeights.Version, weak, !candidate.Complete);
        }

        public static (double Low, double High) Wilson(int successes, int trials)
        {
            if (trials <= 0)
            {
                return (0, 1);
            }

            const double z = BenchmarkViabilityWeights.WilsonZ;
            var p = successes / (double)trials;
            var denominator = 1 + z * z / trials;
            var centre = (p + z * z / ((double)2 * trials)) / denominator;
            var margin = z * Math.Sqrt(p * (1 - p) / trials + z * z / (4.0 * trials * trials)) / denominator;

            return (Math.Max(0, centre - margin), Math.Min(1, centre + margin));
        }

        private static List<BenchmarkViabilityComponent> Others(BenchmarkViabilityInput candidate,
            BenchmarkViabilityInput baseline)
        {
            var list = new List<BenchmarkViabilityComponent>
            {
                new(BenchmarkViabilityWeights.ToolCorrectnessName, BenchmarkViabilityWeights.ToolCorrectness,
                    Ratio(ToolQuality(candidate), ToolQuality(baseline))),
                new(BenchmarkViabilityWeights.ReliabilityName, BenchmarkViabilityWeights.Reliability,
                    Ratio(Reliability(candidate), Reliability(baseline))),
                new(BenchmarkViabilityWeights.EfficiencyName, BenchmarkViabilityWeights.Efficiency,
                    (Inverse(candidate.MeanTokensPerAsk, baseline.MeanTokensPerAsk)
                     + Inverse(1 + candidate.WastedCallsPerAsk, 1 + baseline.WastedCallsPerAsk)) / 2)
            };

            if (candidate.DurationP50Ms is { } own && baseline.DurationP50Ms is { } reference)
            {
                list.Add(new BenchmarkViabilityComponent(BenchmarkViabilityWeights.LatencyName,
                    BenchmarkViabilityWeights.Latency, Inverse(own, reference)));
            }

            return list;
        }

        private static List<BenchmarkViabilityComponent> Absolute(BenchmarkViabilityInput candidate)
        {
            return
            [
                new BenchmarkViabilityComponent(BenchmarkViabilityWeights.ToolCorrectnessName,
                    BenchmarkViabilityWeights.ToolCorrectness, Clamp(ToolQuality(candidate))),
                new BenchmarkViabilityComponent(BenchmarkViabilityWeights.ReliabilityName,
                    BenchmarkViabilityWeights.Reliability, Clamp(Reliability(candidate)))
            ];
        }

        private static double Combine(IReadOnlyList<BenchmarkViabilityComponent> components, double recallRatio)
        {
            var weights = components.Sum(s => s.Weight);
            var total = components.Sum(s => s.Weight *
                                            (s.Name == BenchmarkViabilityWeights.ToolRecallName
                                                ? recallRatio
                                                : s.Value));

            return Math.Round(total / weights * 100, 1);
        }

        private static double Rate(BenchmarkViabilityInput input)
        {
            return input.Asks <= 0 ? 0 : Clamp(input.ToolRecall ?? 0);
        }

        private static double ToolQuality(BenchmarkViabilityInput input)
        {
            return (input.ToolRecall ?? 0) / (1 + Math.Max(0, input.WastedCallsPerAsk))
                                           / (1 + Math.Max(0, input.UnexpectedWriteCalls));
        }

        private static double Reliability(BenchmarkViabilityInput input)
        {
            var total = input.Asks + input.ErroredAsks;
            var notData = total <= 0 ? 0 : input.ErroredAsks / (double)total;

            return (1 - Math.Clamp(input.FlakeRate ?? 0, 0, 1)) * (1 - notData);
        }

        private static double Ratio(double value, double reference)
        {
            return reference <= 0 ? 1 : Clamp(value / reference);
        }

        private static double Inverse(double value, double reference)
        {
            return value <= 0 ? 1 : Clamp(reference / value);
        }

        private static double Clamp(double ratio)
        {
            return Math.Clamp(ratio, 0, 1);
        }
    }
}