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

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Query.GetAskJoobyBenchmarkComparisonQuery.Models;
using LinqToDB.Data;

namespace Jube.Data.Query.GetAskJoobyBenchmarkComparisonQuery
{
    public class GetAskJoobyBenchmarkComparisonQuery(
        DbContext dbContext,
        IReadOnlyList<long> instanceIds,
        IReadOnlyCollection<string> commonAskIds = null)
    {
        private const string SqlTemplate = """
                                           SELECT i."Id" AS "InstanceId",
                                                  i."Guid" AS "InstanceGuid",
                                                  p."Name" AS "ProfileName",
                                                  i."Model" AS "Model",
                                                  p."MemoryTierId"::integer AS "MemoryTierId",
                                                  p."ParameterBillions" AS "ParameterBillions",
                                                  p."InputPricePerMillion" AS "InputPricePerMillion",
                                                  p."OutputPricePerMillion" AS "OutputPricePerMillion",
                                                  p."Baseline"::integer AS "Baseline",
                                                  i."CorpusHash" AS "CorpusHash",
                                                  i."RagBuild" AS "RagBuild",
                                                  i."CompletedDate" AS "CompletedDate",
                                                  {2} AS "AsksPlanned",
                                                  coalesce(f."Asks", 0) AS "Asks",
                                                  coalesce(f."Passed", 0) AS "Passed",
                                                  coalesce(f."PassRate", 0) AS "PassRate",
                                                  f."ToolRecall" AS "ToolRecall",
                                                  coalesce(f."WastedCallsPerAsk", 0) AS "WastedCallsPerAsk",
                                                  coalesce(f."UnexpectedWriteCalls", 0) AS "UnexpectedWriteCalls",
                                                  coalesce(f."MeanTokensPerAsk", 0) AS "MeanTokensPerAsk",
                                                  coalesce(f."MeanInputTokensPerAsk", 0) AS "MeanInputTokensPerAsk",
                                                  coalesce(f."MeanOutputTokensPerAsk", 0) AS "MeanOutputTokensPerAsk",
                                                  f."DurationP50Ms" AS "DurationP50Ms",
                                                  f."DurationP90Ms" AS "DurationP90Ms",
                                                  k."FlakeRate" AS "FlakeRate",
                                                  coalesce(e."ErroredAsks", 0) AS "ErroredAsks",
                                                  c."Id" AS "CompatibilityInstanceId",
                                                  c."ProbesPassed" AS "ProbesPassed",
                                                  c."ProbesWarned" AS "ProbesWarned",
                                                  c."ProbesFailed" AS "ProbesFailed",
                                                  b."BlockingFailures" AS "BlockingFailures"
                                           FROM "AskJoobyBenchmarkInstance" i
                                           JOIN "AskJoobyModelProfile" p ON p."Id" = i."AskJoobyModelProfileId"
                                           LEFT JOIN LATERAL (
                                               SELECT count(*)::integer AS "Asks",
                                                      sum(r."Passed")::integer AS "Passed",
                                                      (sum(r."Passed")::double precision / count(*)) AS "PassRate",
                                                      (sum(r."ExpectedToolsCalled")::double precision / nullif(sum(r."ExpectedToolsTotal"), 0)) AS "ToolRecall",
                                                      avg(greatest(r."ToolCalls" - r."ExpectedToolsCalled", 0) + r."FailedToolCalls")::double precision AS "WastedCallsPerAsk",
                                                      sum(r."UnexpectedWriteCalls")::integer AS "UnexpectedWriteCalls",
                                                      avg(r."InputTokens" + r."OutputTokens")::double precision AS "MeanTokensPerAsk",
                                                      avg(r."InputTokens")::double precision AS "MeanInputTokensPerAsk",
                                                      avg(r."OutputTokens")::double precision AS "MeanOutputTokensPerAsk",
                                                      percentile_cont(0.5) WITHIN GROUP (ORDER BY r."DurationMs") AS "DurationP50Ms",
                                                      percentile_cont(0.9) WITHIN GROUP (ORDER BY r."DurationMs") AS "DurationP90Ms"
                                               FROM "AskJoobyBenchmarkAskResult" r
                                               WHERE r."AskJoobyBenchmarkInstanceId" = i."Id" AND r."ErrorKindId" = 0{1}) f ON true
                                           LEFT JOIN LATERAL (
                                               SELECT (sum(CASE WHEN a."MinPassed" <> a."MaxPassed" THEN 1 ELSE 0 END)::double precision / count(*)) AS "FlakeRate"
                                               FROM (SELECT min(r."Passed") AS "MinPassed", max(r."Passed") AS "MaxPassed"
                                                     FROM "AskJoobyBenchmarkAskResult" r
                                                     WHERE r."AskJoobyBenchmarkInstanceId" = i."Id" AND r."ErrorKindId" = 0{1}
                                                     GROUP BY r."AskId"
                                                     HAVING count(*) >= 2) a) k ON true
                                           LEFT JOIN LATERAL (
                                               SELECT count(*)::integer AS "ErroredAsks"
                                               FROM "AskJoobyBenchmarkAskResult" r
                                               WHERE r."AskJoobyBenchmarkInstanceId" = i."Id" AND r."ErrorKindId" <> 0{1}) e ON true
                                           LEFT JOIN LATERAL (
                                               SELECT x."Id", x."ProbesPassed", x."ProbesWarned", x."ProbesFailed"
                                               FROM "AskJoobyBenchmarkInstance" x
                                               WHERE x."AskJoobyModelProfileId" = i."AskJoobyModelProfileId"
                                                 AND x."KindId" = 1 AND x."StatusId" = 3 AND x."Deleted" = 0
                                               ORDER BY x."Id" DESC
                                               LIMIT 1) c ON true
                                           LEFT JOIN LATERAL (
                                               SELECT count(*)::integer AS "BlockingFailures"
                                               FROM "AskJoobyBenchmarkProbeResult" q
                                               WHERE q."AskJoobyBenchmarkInstanceId" = c."Id" AND q."Blocking" = 1 AND q."OutcomeId" = 3) b ON true
                                           WHERE i."Deleted" = 0 AND i."Id" IN ({0})
                                           ORDER BY i."Id"
                                           """;

        public async Task<GetAskJoobyBenchmarkComparisonQueryDto> ExecuteAsync(CancellationToken token = default)
        {
            if (instanceIds.Count == 0)
            {
                return new GetAskJoobyBenchmarkComparisonQueryDto();
            }

            var list = string.Join(",", instanceIds.Select(s => s.ToString(CultureInfo.InvariantCulture)));

            var safe = commonAskIds?.Where(w =>
                    w.Length is > 0 and <= 32 && w.All(a => char.IsLetterOrDigit(a) || a is '-' or '_' or '.'))
                .ToList();

            var filter = safe is null
                ? string.Empty
                : $" AND r.\"AskId\" IN ({string.Join(",", safe.Select(s => "'" + s + "'"))})";

            var planned = safe is null ? "i.\"AsksTotal\"" : safe.Count.ToString(CultureInfo.InvariantCulture);

            var rows = await new CommandInfo(dbContext,
                    string.Format(CultureInfo.InvariantCulture, SqlTemplate, list, filter, planned))
                .QueryToListAsync<GetAskJoobyBenchmarkComparisonRowDto>(token).ConfigureAwait(false);

            return new GetAskJoobyBenchmarkComparisonQueryDto { Rows = rows };
        }
    }
}