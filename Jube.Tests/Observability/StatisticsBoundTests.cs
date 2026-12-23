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
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Observability
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class StatisticsBoundTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly DateTime old = new(1990, 3, 3, 12, 0, 0, DateTimeKind.Utc);
        private readonly string marker = $"{DatabaseFixture.Prefix}{Guid.NewGuid():N}";

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var db = fx.GetDbContext();
            await db.OpenTelemetryMetric.Where(w => w.Instance == marker).DeleteAsync();
            await db.ApplicationLogEntry.Where(w => w.Instance == marker).DeleteAsync();
        }

        [Fact]
        public void TheMedianOfAColumnOfEqualValuesIsLinearithmicNotQuadratic()
        {
            var values = new double[100000];
            var watch = Stopwatch.StartNew();

            var statistics = SummaryStatistics.Compute(values);

            watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(3),
                "100000 equal values took ten seconds when the median was a quickselect");
            statistics.Median.Should().Be(0);
            statistics.Max.Should().Be(0);
        }

        [Theory]
        [InlineData(new double[] { 5 }, 5)]
        [InlineData(new double[] { 3, 1, 2 }, 2)]
        [InlineData(new double[] { 4, 1, 3, 2 }, 2.5)]
        [InlineData(new double[] { 7, 7, 7, 1, 9 }, 7)]
        public void TheMedianIsUnchangedForOrdinaryColumns(double[] values, double median)
        {
            SummaryStatistics.Compute(values).Median.Should().Be(median);
        }

        [Fact]
        public void QuartilesWhiskersAndOutliersFollowTheValues()
        {
            var even = SummaryStatistics.Compute([1, 2, 3, 4, 5]);
            var skewed = SummaryStatistics.Compute([1, 2, 3, 4, 100]);

            even.Count.Should().Be(5);
            even.FirstQuartile.Should().Be(2);
            even.ThirdQuartile.Should().Be(4);
            even.LowerWhisker.Should().Be(1);
            even.UpperWhisker.Should().Be(5);
            even.Outliers.Should().BeEmpty();
            skewed.UpperWhisker.Should().Be(4);
            skewed.OutlierCount.Should().Be(1);
            skewed.Outliers.Should().Equal(100);
        }

        [Fact]
        public void TheOutlierSampleIsBoundedAndKeepsTheExtremes()
        {
            var values = Enumerable.Repeat(0d, 10000).Concat(Enumerable.Range(1, 500).Select(i => (double)i)).ToArray();

            var statistics = SummaryStatistics.Compute(values);

            statistics.OutlierCount.Should().Be(500);
            (statistics.Outliers ?? []).Should().HaveCount(SummaryStatistics.MaximumOutliers);
            (statistics.Outliers ?? []).First().Should().Be(1);
            (statistics.Outliers ?? []).Last().Should().Be(500);
        }

        [Fact]
        public void TheRowCapNeverExceedsTheMaximumAndNeverRaisesARequest()
        {
            SummaryStatistics.Cap(int.MaxValue).Should().Be(SummaryStatistics.MaximumRows);
            SummaryStatistics.Cap(100000).Should().Be(100000);
            SummaryStatistics.Cap(10).Should().Be(10);
            SummaryStatistics.Cap(0).Should().Be(1);
        }

        private async Task SeedAsync(int rows)
        {
            await using var db = fx.GetDbContext();

            await db.BulkCopyAsync(Enumerable.Range(1, rows).Select(i => new OpenTelemetryMetric
            {
                OccurredDate = old.AddSeconds(i), MetricName = "m", InstrumentType = "c", Tags = "", Count = i, Sum = i,
                Min = i, Max = i, CreatedDate = old, Instance = marker
            }));
        }

        [Fact]
        public async Task BelowTheCapTheStatisticsAreOverEveryRowAndAboveItOverTheMostRecentOnlyAsync()
        {
            await SeedAsync(30);
            await using var db = fx.GetDbContext();
            var repository = new OpenTelemetryMetricRepository(db);
            var from = old.AddDays(-1);
            var to = old.AddDays(1);

            var all = await repository.GetStatisticsAsync(from, to, null, null, 100000);
            all.Columns["count"].Should()
                .BeEquivalentTo(SummaryStatistics.Compute([.. Enumerable.Range(1, 30).Select(i => (double)i)]));

            var recent = await repository.GetStatisticsAsync(from, to, null, null, 10);
            recent.Columns["count"].Min.Should().Be(21, "only the ten most recent rows, 21 to 30, are read");
            recent.Columns["count"].Max.Should().Be(30);
            recent.Columns["count"].Median.Should().Be(25.5);
        }

        [Fact]
        public async Task AReadThatRunsPastItsTimeoutGivesNoRowsAndEmptyStatisticsAsync()
        {
            await SeedAsync(3);
            await using var db = fx.GetDbContext();

            var slow = db.OpenTelemetryMetric.Where(w =>
                w.Instance == marker && Sql.Expr<bool>("(SELECT true FROM pg_sleep(4))"));
            var watch = Stopwatch.StartNew();

            var rows = await slow.ToBoundedListAsync(db, 1);

            rows.Should().BeEmpty();
            watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(3.5));
            SummaryStatistics.Build(new System.Collections.Generic.Dictionary<string, double[]> { ["x"] = [] })
                .Columns["x"].Max.Should().Be(0);

            var fast = await db.OpenTelemetryMetric.Where(w => w.Instance == marker).ToBoundedListAsync(db, 1);
            fast.Should().HaveCount(3,
                "an ordinary read is not touched by the timeout, and the previous command timeout is restored");
        }
    }
}