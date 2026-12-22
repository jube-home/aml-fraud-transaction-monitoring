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

using FluentAssertions;
using Jube.Service.DynamicSql;
using Xunit;

namespace Jube.Test.Audit.Features.Visualisation
{
    [Trait("Category", "Unit")]
    public sealed class SqlPlanParserTests
    {
        private static readonly string[] plan =
        [
            "Hash Join  (cost=1.50..230.75 rows=1200 width=8)",
            "  ->  Seq Scan on \"Archive\" a  (cost=0.00..100.00 rows=5000 width=4)",
            "  ->  Index Scan using ix_case on \"Case\" c",
            "  ->  Index Only Scan Backward using ix2 on case_event",
            "  ->  Bitmap Index Scan on ix3",
            "  ->  Seq Scan on \"Archive\" b"
        ];

        [Fact]
        public void TheRootCostsAndRowsAreReadFromTheFirstLine()
        {
            var summary = SqlPlanParser.Parse(plan);

            summary.StartupCost.Should().Be(1.5);
            summary.TotalCost.Should().Be(230.75);
            summary.EstimatedRows.Should().Be(1200);
        }

        [Fact]
        public void SequentialAndIndexedTablesAreListedOnceWithQuotesRemovedAndTheLinesKept()
        {
            var summary = SqlPlanParser.Parse(plan);

            summary.SequentialScans.Should().Equal("Archive");
            summary.IndexScans.Should().Equal("Case", "case_event", "ix3");
            summary.PlanLines.Should().Equal(plan);
        }

        [Fact]
        public void TheSequentialScanCostCountsOnlyTheScansThatReadEveryRow()
        {
            SqlPlanParser.SequentialScanCost(plan).Should().Be(100);
        }

        [Fact]
        public void APlanWithoutLinesIsAllZeroAndEmpty()
        {
            var summary = SqlPlanParser.Parse([]);

            summary.TotalCost.Should().Be(0);
            summary.StartupCost.Should().Be(0);
            summary.EstimatedRows.Should().Be(0);
            summary.SequentialScans.Should().BeEmpty();
            summary.IndexScans.Should().BeEmpty();
        }
    }
}