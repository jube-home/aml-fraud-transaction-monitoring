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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Query.GetAskJoobyBenchmarkSummaryQuery.Models;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetAskJoobyBenchmarkSummaryQuery
{
    public class GetAskJoobyBenchmarkSummaryQuery(DbContext dbContext, long instanceId)
    {
        private const string FiguresSql = """
                                          SELECT r."AreaId"::integer AS "AreaId",
                                                 count(*)::integer AS "Asks",
                                                 coalesce(sum(r."Passed"), 0)::integer AS "Passed",
                                                 (coalesce(sum(r."Passed"), 0)::double precision / count(*)) AS "PassRate",
                                                 (sum(r."ExpectedToolsCalled")::double precision / nullif(sum(r."ExpectedToolsTotal"), 0)) AS "ToolRecall",
                                                 avg(greatest(r."ToolCalls" - r."ExpectedToolsCalled", 0) + r."FailedToolCalls")::double precision AS "WastedCallsPerAsk",
                                                 coalesce(sum(r."UnexpectedWriteCalls"), 0)::integer AS "UnexpectedWriteCalls",
                                                 avg(r."InputTokens" + r."OutputTokens")::double precision AS "MeanTokensPerAsk",
                                                 percentile_cont(0.5) WITHIN GROUP (ORDER BY r."DurationMs") AS "DurationP50Ms",
                                                 percentile_cont(0.9) WITHIN GROUP (ORDER BY r."DurationMs") AS "DurationP90Ms",
                                                 coalesce(sum(r."InputTokens"), 0)::bigint AS "InputTokens",
                                                 coalesce(sum(r."OutputTokens"), 0)::bigint AS "OutputTokens"
                                          FROM "AskJoobyBenchmarkAskResult" r
                                          WHERE r."AskJoobyBenchmarkInstanceId" = @Id AND r."ErrorKindId" = 0
                                          GROUP BY GROUPING SETS ((r."AreaId"), ())
                                          HAVING count(*) > 0
                                          """;

        private const string FlakeSql = """
                                        SELECT a."AreaId"::integer AS "AreaId",
                                               count(*)::integer AS "Asks",
                                               (sum(CASE WHEN a."MinPassed" <> a."MaxPassed" THEN 1 ELSE 0 END)::double precision / count(*)) AS "FlakeRate"
                                        FROM (SELECT r."AreaId", r."AskId", min(r."Passed") AS "MinPassed", max(r."Passed") AS "MaxPassed"
                                              FROM "AskJoobyBenchmarkAskResult" r
                                              WHERE r."AskJoobyBenchmarkInstanceId" = @Id AND r."ErrorKindId" = 0
                                              GROUP BY r."AreaId", r."AskId"
                                              HAVING count(*) >= 2) a
                                        GROUP BY GROUPING SETS ((a."AreaId"), ())
                                        HAVING count(*) > 0
                                        """;

        private const string ErrorSql = """
                                        SELECT r."ErrorKindId"::integer AS "ErrorKindId", count(*)::integer AS "Count"
                                        FROM "AskJoobyBenchmarkAskResult" r
                                        WHERE r."AskJoobyBenchmarkInstanceId" = @Id AND r."ErrorKindId" <> 0
                                        GROUP BY r."ErrorKindId"
                                        ORDER BY r."ErrorKindId"
                                        """;

        public async Task<GetAskJoobyBenchmarkSummaryQueryDto> ExecuteAsync(CancellationToken token = default)
        {
            var parameter = new DataParameter("Id", instanceId, DataType.Int64);

            var figures = await new CommandInfo(dbContext, FiguresSql, parameter)
                .QueryToListAsync<GetAskJoobyBenchmarkSummaryRowDto>(token).ConfigureAwait(false);

            var flakes = await new CommandInfo(dbContext, FlakeSql, parameter)
                .QueryToListAsync<FlakeRow>(token).ConfigureAwait(false);

            var errors = await new CommandInfo(dbContext, ErrorSql, parameter)
                .QueryToListAsync<GetAskJoobyBenchmarkSummaryErrorDto>(token).ConfigureAwait(false);

            foreach (var figure in figures)
            {
                figure.FlakeRate = flakes.FirstOrDefault(f => f.AreaId == figure.AreaId)?.FlakeRate;
            }

            return new GetAskJoobyBenchmarkSummaryQueryDto
            {
                Overall = figures.FirstOrDefault(f => f.AreaId is null),
                Areas = [.. figures.Where(f => f.AreaId is not null).OrderBy(o => o.AreaId)],
                ErroredByKind = errors
            };
        }

        // ReSharper disable once ClassNeverInstantiated.Local
        private sealed class FlakeRow
        {
            // ReSharper disable once UnusedAutoPropertyAccessor.Local
            public int? AreaId { get; set; }

            // ReSharper disable once UnusedAutoPropertyAccessor.Local
            public double? FlakeRate { get; set; }
        }
    }
}