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
using System.Text.RegularExpressions;
using System.Xml;
using FluentAssertions;
using Jube.Dto.Payload;
using Jube.Resources;
using Jube.Service.Charts;
using Jube.Test.Service.Query.FormModel;
using Xunit;

namespace Jube.Test.Service.ExhaustiveCharts
{
    [Trait("Category", "Service")]
    public sealed class StatisticsBoxPlotChartRendererTests
    {
        private static ColumnStatistics Statistics(IReadOnlyList<double>? outliers = null, int count = 5,
            double lower = 1, double first = 2, double median = 3, double third = 4, double upper = 5)
        {
            return new ColumnStatistics(lower, upper, median, median, 1, [], count, first, third, lower, upper,
                outliers?.Count ?? 0, outliers ?? []);
        }

        private static string Render(ColumnStatistics statistics, string title = "Total", bool dark = false,
            string? color = null)
        {
            return StatisticsBoxPlotChartRenderer.Render(
                new StatisticsChartRequest(title, "ms", dark, color, statistics, "UserLogin"));
        }

        [Fact]
        public void TheBoxItsMedianAndEachOutlierAreDrawn()
        {
            var svg = Render(Statistics([50, 60]));

            Regex.Matches(svg, "class=\"box m\"").Count.Should().Be(1);
            Regex.Matches(svg, "class=\"med\"").Count.Should().Be(1);
            Regex.Matches(svg, "class=\"out\"").Count.Should().Be(2);
            svg.Should().Contain("Value (ms)").And.Contain("Quartiles, whiskers and outliers");
        }

        [Fact]
        public void AConstantColumnStillRenders()
        {
            var svg = Render(Statistics(lower: 7, first: 7, median: 7, third: 7, upper: 7));

            new XmlDocument { XmlResolver = null }.Invoking(d => d.LoadXml(svg)).Should().NotThrow();
        }

        [Fact]
        public void NoRowsNonFiniteOutOfOrderOrOversizedStatisticsAreRefused()
        {
            var none = () => Render(Statistics(count: 0));
            var infinite = () => Render(Statistics(upper: double.PositiveInfinity));
            var disordered = () => Render(Statistics(first: 4.5));
            var oversized = () => Render(Statistics(new double[StatisticsBoxPlotChartRenderer.MaximumOutliers + 1]));
            var missing = () => Render(null!);

            none.Should().Throw<ArgumentException>();
            infinite.Should().Throw<ArgumentException>();
            disordered.Should().Throw<ArgumentException>();
            oversized.Should().Throw<ArgumentException>();
            missing.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void TheThemeAndColourAreTheCallersAndAHostileTitleIsEscaped()
        {
            var statistics = Statistics();
            var invalid = () => Render(statistics, color: "navy");

            Render(statistics, dark: true).Should().NotBe(Render(statistics));
            Render(statistics, color: "#005f7f").Should().ContainEquivalentOf("#005f7f");
            Render(statistics, "<script>alert(1)</script>").Should().NotContainEquivalentOf("<script");
            invalid.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void TheSubtitleFollowsTheLocalizer()
        {
            var strings = new DictionaryLocalizer(new Dictionary<string, string>
            {
                [StatisticsChartResources.BoxPlotSubtitle] = "Kwartyle"
            });

            StatisticsBoxPlotChartRenderer
                .Render(new StatisticsChartRequest("Total", null, false, null, Statistics(), "UserLogin"), strings)
                .Should().Contain("Kwartyle");
        }
    }
}
