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
using Jube.Data.Poco;
using Jube.Engine.Exhaustive.Optimisation;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Features.Exhaustive
{
    [Trait("Category", "Unit")]
    public sealed class DataSplitterSyntheticTests
    {
        private static readonly double[][] data = [.. Enumerable.Range(0, 100).Select(i => new[] { (double)i })];

        private static readonly double[][] outputs =
        [
            .. Enumerable.Range(0, 100).Select(i => new[] { (double)(i % 2) })
        ];

        private static readonly double[][] syntheticData =
        [
            .. Enumerable.Range(0, 5).Select(i => new[] { 1000d + i })
        ];

        private static readonly double[][] syntheticOutput = [.. Enumerable.Range(0, 5).Select(_ => new[] { 1d })];

        private sealed record Partitions(
            double[][] TrainData,
            double[][] TrainOutput,
            double[][] ValidationData,
            double[][] TestData);

        private static Partitions Split(double[][]? synthetic, double[][]? syntheticOut)
        {
            new DataSplitter(7, TestLog.NoOp).SplitData(0.6, 0.2, 0.2,
                new ExhaustiveSearchInstanceTrialInstance { Id = 1 }, data, outputs,
                out var dataTraining, out var outputsTraining, out var dataCrossValidation, out _,
                out var dataTesting, out _, synthetic!, syntheticOut!);

            return new Partitions(dataTraining, outputsTraining, dataCrossValidation, dataTesting);
        }

        [Fact]
        public void TheSameSeedYieldsTheSamePartitionsInTheSameOrder()
        {
            var first = Split(null, null);
            var second = Split(null, null);

            second.TrainData.Select(s => s[0]).Should().Equal(first.TrainData.Select(s => s[0]));
            second.ValidationData.Select(s => s[0]).Should().Equal(first.ValidationData.Select(s => s[0]));
            second.TestData.Select(s => s[0]).Should().Equal(first.TestData.Select(s => s[0]));
        }

        [Fact]
        public void SyntheticRowsAreAppendedToTheTrainingPartitionOnly()
        {
            var plain = Split(null, null);
            var withSynthetic = Split(syntheticData, syntheticOutput);

            withSynthetic.TrainData.Should().HaveCount(plain.TrainData.Length + 5);
            withSynthetic.TrainData.Take(plain.TrainData.Length).Select(s => s[0]).Should()
                .Equal(plain.TrainData.Select(s => s[0]));
            withSynthetic.TrainData.Skip(plain.TrainData.Length).Should().Equal(syntheticData);
            withSynthetic.TrainOutput.Should().HaveCount(plain.TrainOutput.Length + 5);
            withSynthetic.ValidationData.Select(s => s[0]).Should().Equal(plain.ValidationData.Select(s => s[0]));
            withSynthetic.TestData.Select(s => s[0]).Should().Equal(plain.TestData.Select(s => s[0]));
        }

        [Fact]
        public void SyntheticRowsWithoutSyntheticOutputAppendNothing()
        {
            var plain = Split(null, null);
            var partial = Split(syntheticData, null);

            partial.TrainData.Should().HaveCount(plain.TrainData.Length);
        }
    }
}