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

using Jube.Analytics.Preparation.Models;

namespace Jube.Analytics.Preparation
{
    public static class TrainingDataResampling
    {
        public static LabelledRows Split(LabelledRows data, double validationFraction, double testFraction, int seed)
        {
            var partitions = TrainingPartitioner.Assign(data.Labels, validationFraction, testFraction, seed);

            return data with
            {
                Metadata = data.Metadata with
                {
                    Partitions = partitions,
                    PopulationRate = data.Metadata.PopulationRate ?? data.Labels.Average(),
                    Steps = [.. data.Metadata.Steps, "Split"]
                }
            };
        }

        public static bool TrainHoldsBothClasses(LabelledRows data)
        {
            var train = TrainingPartitioner.Indices(data.Metadata.Partitions!).Train;

            return train.Any(row => data.Labels[row] > 0.5) && train.Any(row => data.Labels[row] <= 0.5);
        }

        public static LabelledRows Balance(LabelledRows data, int seed)
        {
            var train = TrainingPartitioner.Indices(data.Metadata.Partitions!).Train;
            var trainLabels = train.Select(row => data.Labels[row]).ToArray();
            var positives = (int)trainLabels.Sum();
            var target = ClassTarget.PerClass(positives, train.Length - positives, false, null);
            var kept = ClassBalancer.Downsample(trainLabels, target, new Random(seed))
                .Select(index => train[index]);
            var result = Keep(data, train, kept, [], 0d);

            return result with
            {
                Metadata = result.Metadata with
                {
                    Balanced = true,
                    TargetPerClass = target,
                    Steps = [.. data.Metadata.Steps, "Balance"]
                }
            };
        }

        public static (LabelledRows Data, string SkipReason) Bootstrap(LabelledRows data, int? bootstrapTo,
            int seed)
        {
            var random = new Random(seed);
            var train = TrainingPartitioner.Indices(data.Metadata.Partitions!).Train;
            var trainLabels = train.Select(row => data.Labels[row]).ToArray();
            var positives = (int)trainLabels.Sum();
            var target = ClassTarget.PerClass(positives, train.Length - positives, true, bootstrapTo);
            var kept = ClassBalancer.Downsample(trainLabels, target, random).Select(index => train[index]).ToArray();
            var sample = MinorityBootstrapper.Sample([.. kept.Select(row => data.Rows[row])],
                [.. kept.Select(row => data.Labels[row])], target, random);

            if (sample.Skipped && sample.MinorityRows < target)
            {
                return (data, sample.SkipReason);
            }

            var result = Keep(data, train, kept, sample.Rows, sample.Label);

            return (result with
            {
                Metadata = result.Metadata with
                {
                    Balanced = true,
                    TargetPerClass = target,
                    SyntheticRows = sample.Rows.Length,
                    Steps = [.. data.Metadata.Steps, "Bootstrap"]
                }
            }, sample.SkipReason);
        }

        private static LabelledRows Keep(LabelledRows data, int[] train, IEnumerable<int> kept,
            double[][] synthetic, double syntheticLabel)
        {
            var removed = train.Except(kept).ToHashSet();
            var rows = Enumerable.Range(0, data.Rows.Length).Where(row => !removed.Contains(row)).ToArray();
            var partitions = data.Metadata.Partitions!;

            return new LabelledRows(
                [.. rows.Select(row => data.Rows[row]), .. synthetic],
                [.. rows.Select(row => data.Labels[row]), .. synthetic.Select(_ => syntheticLabel)],
                data.Metadata with
                {
                    Partitions =
                    [
                        .. rows.Select(row => partitions[row]),
                        .. synthetic.Select(_ => (byte)PartitionKind.Train)
                    ]
                });
        }
    }
}
