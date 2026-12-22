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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Query.GetModelMonitoringThresholdsQuery;
using Jube.Dto.Options;
using LinqToDB.Data;

namespace Jube.Data.Query.GetModelSignalAnalysisQuery
{
    public class GetModelSignalAnalysisQuery(DbContext dbContext)
    {
        public const short AllTransactions = 0;

        private const string Object = "'{}'::jsonb";

        private const string Sql = $$"""
                                     WITH a AS MATERIALIZED (
                                         SELECT a."EntityAnalysisModelInstanceEntryGuid" AS g,
                                                to_char(a."ReferenceDate", 'YYYY-MM') AS month,
                                                a."ResponseElevationOutcomeId" AS outcome,
                                                a."Json" AS j,
                                                CASE WHEN jsonb_typeof(a."Json" -> 'thresholdBreach') = 'object' THEN a."Json" -> 'thresholdBreach' ELSE {{Object}} END AS breach,
                                                NOT EXISTS (SELECT 1 FROM "ArchiveTag" t
                                                    WHERE t."EntityAnalysisModelInstanceEntryGuid" = a."EntityAnalysisModelInstanceEntryGuid"
                                                      AND (t."Deleted" IS NULL OR t."Deleted" = 0) AND t."Name" IS NOT NULL) AS untagged
                                         FROM "Archive" a
                                         WHERE a."EntityAnalysisModelId" = @model AND a."ReferenceDate" >= @from
                                     ),
                                     score AS (
                                         SELECT f.source, e.key AS name, a.g, a.month, a.outcome, a.untagged, a.breach,
                                                CASE jsonb_typeof(e.value)
                                                    WHEN 'number' THEN (e.value #>> '{}')::double precision
                                                    WHEN 'object' THEN CASE WHEN jsonb_typeof(e.value -> 'value') = 'number'
                                                        THEN (e.value ->> 'value')::double precision END
                                                END AS value
                                         FROM a
                                         CROSS JOIN (VALUES (1::smallint, 'exhaustiveAdaptation'), (2::smallint, 'advancedAnalyticsAdaptation'),
                                             (3::smallint, 'httpAdaptation')) f(source, facet)
                                         CROSS JOIN LATERAL jsonb_each(CASE WHEN jsonb_typeof(a.j -> f.facet) = 'object' THEN a.j -> f.facet ELSE {{Object}} END) e
                                     ),
                                     signal AS (
                                         SELECT 0::smallint AS source, ''::text AS name, a.g, a.month, a.outcome, a.untagged, true AS fired
                                         FROM a
                                         UNION ALL
                                         SELECT 5::smallint, k, a.g, a.month, a.outcome, a.untagged, true
                                         FROM a
                                         CROSS JOIN LATERAL jsonb_object_keys(CASE WHEN jsonb_typeof(a.j -> 'activation') = 'object' THEN a.j -> 'activation' ELSE {{Object}} END) k
                                         UNION ALL
                                         SELECT s.source, s.name, s.g, s.month, s.outcome, s.untagged,
                                                CASE WHEN jsonb_typeof(s.breach -> s.name) = 'boolean' THEN (s.breach ->> s.name)::boolean
                                                     ELSE s.value >= coalesce(t.threshold, @default) END
                                         FROM score s
                                         LEFT JOIN unnest(@sources, @names, @thresholds) t(source, name, threshold)
                                             ON t.source = s.source AND t.name = s.name
                                         WHERE s.value IS NOT NULL
                                     )
                                     SELECT s.source AS "SourceId", s.name AS "Name", s.month AS "Month", NULL::text AS "Tag",
                                            count(*)::integer AS "Observed",
                                            count(*) FILTER (WHERE s.fired)::integer AS "Fired",
                                            count(*) FILTER (WHERE s.fired AND s.outcome = @hold)::integer AS "Held",
                                            count(*) FILTER (WHERE s.fired AND s.outcome = @decline)::integer AS "Declined",
                                            count(*) FILTER (WHERE s.fired AND s.untagged)::integer AS "Untagged"
                                     FROM signal s
                                     GROUP BY s.source, s.name, ROLLUP (s.month)
                                     UNION ALL
                                     SELECT s.source, s.name, s.month, t."Name", 0, count(DISTINCT s.g)::integer, 0, 0, 0
                                     FROM signal s
                                     JOIN "ArchiveTag" t ON t."EntityAnalysisModelInstanceEntryGuid" = s.g
                                         AND (t."Deleted" IS NULL OR t."Deleted" = 0) AND t."Name" IS NOT NULL
                                     WHERE s.fired AND NOT s.untagged
                                     GROUP BY s.source, s.name, t."Name", ROLLUP (s.month)
                                     """;

        public Task<List<GetModelSignalAnalysisQueryDto>> ExecuteAsync(int entityAnalysisModelId, DateTime from,
            IReadOnlyCollection<GetModelMonitoringThresholdsQueryDto> thresholds, CancellationToken token = default)
        {
            return dbContext.QueryToListAsync<GetModelSignalAnalysisQueryDto>(Sql, token,
                new DataParameter("model", entityAnalysisModelId),
                new DataParameter("from", from),
                new DataParameter("default",
                    GetModelMonitoringThresholdsQuery.GetModelMonitoringThresholdsQuery.Default),
                new DataParameter("hold", (short)ResponseElevationOutcome.Hold),
                new DataParameter("decline", (short)ResponseElevationOutcome.Decline),
                new DataParameter("sources", thresholds.Select(t => t.SourceId).ToArray()),
                new DataParameter("names", thresholds.Select(t => t.ScoreName).ToArray()),
                new DataParameter("thresholds", thresholds.Select(t => t.MonitoringThreshold).ToArray()));
        }
    }
}