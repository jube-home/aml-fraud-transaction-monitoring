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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query.GetFirstResponderLastSampleDateQuery.Models;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Sources;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Service.Query.FirstResponder
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class FirstResponderIndexCoverageTests(DatabaseFixture fx)
    {
        private static readonly string[] sampledTables =
        [
            "DotNetRuntimeMetric", "BackgroundJobPerformanceCounter", "BackgroundQueuePerformanceCounter",
            "HAProxyServerStatus", "HAProxyReachabilityProbe", "OverlayNetworkTaskDrift"
        ];

        public static TheoryData<string, string> WindowedReads()
        {
            var data = new TheoryData<string, string>();

            var aggregates = FirstResponderCatalogue.Sources.OfType<AggregateCheckSource>()
                .SelectMany(s => s.Bindings).Select(s => s.Aggregate).Where(w => w.Windowed)
                .Select(s => (s.Table, s.TimeColumn));

            foreach (var (table, timeColumn) in aggregates.Concat(sampledTables.Select(s => (s, "CreatedDate")))
                         .Distinct()
                         .OrderBy(o => o.Item1, StringComparer.Ordinal))
            {
                data.Add(table, timeColumn);
            }

            return data;
        }

        [Fact]
        public void EverySampledTableOfTheHandWrittenSourcesIsListed()
        {
            Enum.GetValues<FirstResponderSampledTable>().Should().HaveCount(sampledTables.Length);
        }

        [Theory]
        [MemberData(nameof(WindowedReads))]
        public async Task EveryWindowedReadIsServedByAnIndexLedByItsTimeColumnAsync(string table, string timeColumn)
        {
            await using var dbContext = fx.GetDbContext();

            var leading = await dbContext.QueryToListAsync<string>(
                "SELECT a.attname::text FROM pg_index i JOIN pg_class t ON t.oid = i.indrelid " +
                "JOIN pg_namespace n ON n.oid = t.relnamespace AND n.nspname = current_schema() " +
                "JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = i.indkey[0] " +
                "WHERE t.relname = @table AND i.indisvalid AND i.indpred IS NULL",
                new DataParameter("table", table));

            leading.Should().Contain(timeColumn,
                "the first responder reads {0} over a window of {1} and must not scan the whole table", table,
                timeColumn);
        }
    }
}