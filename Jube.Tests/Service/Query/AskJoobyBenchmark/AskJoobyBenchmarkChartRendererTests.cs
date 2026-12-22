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
using Jube.Dto.Repository.AskJoobyBenchmarkInstance;
using Jube.Service.Charts;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyBenchmarkChartRendererTests
    {
        [Fact]
        public void NoAreasRendersTheEmptyChartNotAnError()
        {
            var svg = AskJoobyBenchmarkChartRenderer.PassRateByArea([]);

            svg.Should().StartWith("<svg").And.Contain(AskJoobyBenchmarkChartRenderer.EmptyMessage);
        }

        [Fact]
        public void AnAreaRowIsDrawnWithItsPassRate()
        {
            var svg = AskJoobyBenchmarkChartRenderer.PassRateByArea(
            [
                new AskJoobyBenchmarkInstanceSummaryRowDto { AreaId = 1, Asks = 4, Passed = 3, PassRate = 0.75 }
            ]);

            svg.Should().StartWith("<svg").And.Contain("Pass rate by capability area");
        }

        [Fact]
        public void ARowWithNoAreaIsLeftOutOfTheAreaChart()
        {
            var svg = AskJoobyBenchmarkChartRenderer.PassRateByArea(
            [
                new AskJoobyBenchmarkInstanceSummaryRowDto { AreaId = null, Asks = 4, Passed = 3, PassRate = 0.75 }
            ]);

            svg.Should().Contain(AskJoobyBenchmarkChartRenderer.EmptyMessage);
        }

        [Fact]
        public void TheComparisonIsCappedAtTheMaximumNumberOfRuns()
        {
            var rows = Enumerable.Range(0, AskJoobyBenchmarkChartRenderer.MaximumRuns + 5)
                .Select(i => new AskJoobyBenchmarkInstanceComparisonRowDto
                {
                    ProfileName = $"model-{i:D2}", Model = "m", PassRate = 0.5
                }).ToList();

            var svg = AskJoobyBenchmarkChartRenderer.ComparePassRate(rows);

            svg.Should().Contain("model-00").And.NotContain($"model-{AskJoobyBenchmarkChartRenderer.MaximumRuns:D2}");
        }

        [Fact]
        public void NoRunsRendersTheEmptyComparison()
        {
            AskJoobyBenchmarkChartRenderer.ComparePassRate([]).Should()
                .Contain(AskJoobyBenchmarkChartRenderer.EmptyMessage);
        }
    }
}