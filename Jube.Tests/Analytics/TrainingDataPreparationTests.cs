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
using FluentAssertions;
using Jube.Analytics.Datasets;
using Jube.Analytics.Datasets.Models;
using Jube.Analytics.Preparation;
using Jube.Analytics.Preparation.Models;
using Xunit;

namespace Jube.Test.Analytics
{
    [Trait("Category", "Unit")]
    public sealed class TrainingDataPreparationTests
    {
        private static LabelledRows Data(int rows = 600, int positives = 60)
        {
            var random = new Random(5);
            var labels = Enumerable.Range(0, rows).Select(i => i < positives ? 1d : 0d).ToArray();
            var values = labels.Select(label => new[]
                { random.NextDouble() + label * 0.3, random.NextDouble(), random.NextDouble() * 4 }).ToArray();

            return new LabelledRows(values, labels, new TrainingDataMetadata { VariableNames = ["a", "b", "c"] });
        }

        private static List<string> Held(LabelledRows data, PartitionKind kind)
        {
            return
            [
                .. Enumerable.Range(0, data.Rows.Length)
                    .Where(row => data.Metadata.Partitions![row] == (byte)kind)
                    .Select(row => $"{data.Labels[row]}|{string.Join(",", data.Rows[row])}")
            ];
        }

        [Fact]
        public void DownsamplingKeepsTheSameSurvivorsAsTheExhaustiveLoopItReplaced()
        {
            var labels = Data().Labels;
            var random = new Random(123);
            var removed = new HashSet<int>();

            foreach (var (classValue, held) in new[] { (1d, 60), (0d, 540) })
            {
                var excess = held - 60;

                while (excess > 0)
                {
                    var row = random.Next(0, labels.Length);

                    if (Math.Abs(labels[row] - classValue) < 0.0001 && removed.Add(row))
                    {
                        excess--;
                    }
                }
            }

            ClassBalancer.Downsample(labels, 60, new Random(123)).Should()
                .Equal(Enumerable.Range(0, labels.Length).Where(row => !removed.Contains(row)));
        }

        [Theory]
        [InlineData(60, 540, false, null, 60)]
        [InlineData(60, 540, true, null, 540)]
        [InlineData(60, 540, true, 400, 200)]
        [InlineData(60, 540, true, 1, 1)]
        public void TheTargetPerClassMatchesExhaustive(int positives, int negatives, bool bootstrap,
            int? bootstrapTo, int expected)
        {
            ClassTarget.PerClass(positives, negatives, bootstrap, bootstrapTo).Should().Be(expected);
        }

        [Theory]
        [InlineData(0, 0, 0)]
        [InlineData(0, 1, 1)]
        [InlineData(-3, 7, 2)]
        public void ColumnsAreTypedAsExhaustiveTypedThem(double minimum, double maximum, byte expected)
        {
            ColumnNormalisation.TypeFor(minimum, maximum).Should().Be(expected);
        }

        [Fact]
        public void BalancingAndBootstrappingChangeTheTrainRowsOnly()
        {
            var split = TrainingDataResampling.Split(Data(), 0.15, 0.15, 3);

            var balanced = TrainingDataResampling.Balance(split, 4);
            var (bootstrapped, skip) = TrainingDataResampling.Bootstrap(split, 600, 4);

            foreach (var changed in new[] { balanced, bootstrapped })
            {
                Held(changed, PartitionKind.Validation).Should().Equal(Held(split, PartitionKind.Validation));
                Held(changed, PartitionKind.Test).Should().Equal(Held(split, PartitionKind.Test));
                changed.Metadata.PopulationRate.Should().Be(0.1);
                changed.Rows.Should().HaveCount(changed.Metadata.Partitions!.Length);
            }

            var balancedTrain = Held(balanced, PartitionKind.Train);
            balancedTrain.Count(row => row.StartsWith("1|")).Should()
                .Be(balancedTrain.Count(row => row.StartsWith("0|")));

            skip.Should().BeEmpty();
            bootstrapped.Metadata.SyntheticRows.Should().BeGreaterThan(0);
            var train = Held(bootstrapped, PartitionKind.Train);
            train.Count(row => row.StartsWith("1|")).Should().Be(train.Count(row => row.StartsWith("0|")));
        }

        [Fact]
        public void AShuffledOrderHoldsEveryRowOnceAndRepeatsWithItsSeed()
        {
            var order = RowShuffle.Order(100, new Random(3));

            order.Order().Should().Equal(Enumerable.Range(0, 100));
            order.Should().NotEqual(Enumerable.Range(0, 100));
            RowShuffle.Order(100, new Random(3)).Should().Equal(order);
        }

        [Fact]
        public void PartitionsCoverEveryRowOnceAndKeepBothClassesInEachPart()
        {
            var labels = Data().Labels;

            var partitions = TrainingPartitioner.Assign(labels, 0.2, 0.1, 7);
            var split = TrainingPartitioner.Indices(partitions);

            split.Train.Concat(split.Validation).Concat(split.Test).Order()
                .Should().Equal(Enumerable.Range(0, labels.Length));
            split.Validation.Should().HaveCount(120);
            split.Test.Should().HaveCount(60);
            split.Validation.Sum(row => labels[row]).Should().Be(12);
            split.Test.Sum(row => labels[row]).Should().Be(6);
        }

        [Fact]
        public void TheMinorityBootstrapperFillsTheDeficitWithFiniteRows()
        {
            var data = Data();

            var result = MinorityBootstrapper.Sample(data.Rows, data.Labels, 100, new Random(2));

            result.Label.Should().Be(1d);
            result.MinorityRows.Should().Be(60);
            result.Rows.Should().HaveCount(40);
            result.Rows.Should().OnlyContain(row => row.Length == 3 && row.All(double.IsFinite));
            MinorityBootstrapper.Sample(data.Rows, data.Labels, 60, new Random(2)).SkipReason
                .Should().Be("NotRequired");
        }

        [Fact]
        public void BootstrappingOneMinorityRowLeavesTheDataAsItWas()
        {
            var split = TrainingDataResampling.Split(Data(100, 1), 0d, 0.1, 4);

            var (result, reason) = TrainingDataResampling.Bootstrap(split, 50, 4);

            reason.Should().Be("TooFewRows");
            result.Should().BeSameAs(split);
            result.Metadata.Balanced.Should().BeFalse();
        }

        [Fact]
        public void PackingWithMetadataRoundTripsAndPlainPackingStillReads()
        {
            double[] values = [1, 2, 3, 4];
            var metadata = new TrainingDataMetadata { VariableNames = ["a"], Partitions = [0, 2] };

            var packed = AdvancedAnalyticsPacking.Pack(values, metadata);

            AdvancedAnalyticsPacking.Unpack(packed, AdvancedAnalyticsPacking.MetadataVersion).Should().Equal(values);
            AdvancedAnalyticsPacking.ReadMetadata(packed, AdvancedAnalyticsPacking.MetadataVersion)!.Partitions
                .Should().Equal(0, 2);
            AdvancedAnalyticsPacking.ReadMetadata(AdvancedAnalyticsPacking.Pack(values),
                AdvancedAnalyticsPacking.CurrentVersion).Should().BeNull();
        }

        [Fact]
        public void TheScreenNamesConstantLeakingAndCorrelatedColumns()
        {
            var labels = Enumerable.Range(0, 100).Select(i => i % 2 == 0 ? 1d : 0d).ToArray();
            var rows = Enumerable.Range(0, 100)
                .Select(i => new[] { 7d, labels[i], i, i * 2d }).ToArray();

            ColumnScreen.NeverVarying(rows, 4).Should().Equal(0);
            ColumnScreen.SeparatingAlone(rows, labels, 4).Should().Equal(1);
            ColumnScreen.Correlated(rows, 4).Should().ContainSingle(pair => pair.First == 2 && pair.Second == 3);
        }
    }
}
