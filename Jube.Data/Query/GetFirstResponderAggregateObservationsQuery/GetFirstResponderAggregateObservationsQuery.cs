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
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Query.GetFirstResponderAggregateObservationsQuery.Models;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetFirstResponderAggregateObservationsQuery
{
    public class GetFirstResponderAggregateObservationsQuery(DbContext dbContext)
    {
        public static string BuildSql(FirstResponderAggregate aggregate)
        {
            var subjects = aggregate.Subjects.Select((_, i) => $"\"S{i}\"").ToList();
            var partition = aggregate.Subjects.Count == 0
                ? string.Empty
                : $"PARTITION BY {string.Join(", ", aggregate.Subjects)} ";
            var needsLag = aggregate.Measures.Any(a => a.Kind == FirstResponderMeasureKind.Increase);
            var sql = new StringBuilder();

            sql.Append("WITH s AS (SELECT ");

            for (var i = 0; i < aggregate.Subjects.Count; i++)
            {
                sql.Append(aggregate.Subjects[i]).Append(" AS ").Append(subjects[i]).Append(", ");
            }

            sql.Append("ROW_NUMBER() OVER (").Append(partition).Append("ORDER BY \"").Append(aggregate.TimeColumn)
                .Append("\" DESC, \"Id\" DESC) AS \"Latest\"");

            for (var i = 0; i < aggregate.Measures.Count; i++)
            {
                var source = Source(aggregate.Measures[i]);

                if (source is not null)
                {
                    sql.Append(", ").Append(source).Append(" AS \"V").Append(i).Append('"');
                }
            }

            sql.Append(" FROM \"").Append(aggregate.Table).Append('"');

            var predicates = new List<string>();

            if (aggregate.Windowed)
            {
                predicates.Add($"\"{aggregate.TimeColumn}\" >= @From AND \"{aggregate.TimeColumn}\" < @To");
            }

            if (!string.IsNullOrEmpty(aggregate.Filter))
            {
                predicates.Add($"({aggregate.Filter})");
            }

            if (predicates.Count > 0)
            {
                sql.Append(" WHERE ").Append(string.Join(" AND ", predicates));
            }

            if (needsLag)
            {
                sql.Append(" WINDOW w AS (").Append(partition).Append("ORDER BY \"").Append(aggregate.TimeColumn)
                    .Append("\", \"Id\")");
            }

            sql.Append(") SELECT ");

            sql.Append(subjects.Count == 0
                ? "NULL::text"
                : $"concat_ws(' / ', {string.Join(", ", subjects)})");

            sql.Append(" AS \"Subject\", COUNT(*)::bigint AS \"Samples\", jsonb_build_object(");

            sql.Append(string.Join(", ",
                aggregate.Measures.Select((m, i) => $"'{m.Name}', {Reduce(m, i)}")));

            sql.Append(")::text AS \"Measures\" FROM s");

            if (subjects.Count > 0)
            {
                sql.Append(" GROUP BY ").Append(string.Join(", ", subjects)).Append(" ORDER BY 1");
            }
            else
            {
                sql.Append(" HAVING COUNT(*) > 0");
            }

            return sql.ToString();
        }

        public Task<List<GetFirstResponderAggregateObservationsQueryDto>> ExecuteAsync(
            FirstResponderAggregate aggregate, DateTime from, DateTime to, CancellationToken token = default)
        {
            return new CommandInfo(dbContext, BuildSql(aggregate),
                    new DataParameter("From", from, DataType.DateTime2),
                    new DataParameter("To", to, DataType.DateTime2))
                .QueryToListAsync<GetFirstResponderAggregateObservationsQueryDto>(token);
        }

        private static string Source(FirstResponderMeasure measure)
        {
            return measure.Kind switch
            {
                FirstResponderMeasureKind.Count => null,
                FirstResponderMeasureKind.CountWhere => $"CASE WHEN ({measure.Expression}) THEN 1 ELSE 0 END",
                FirstResponderMeasureKind.Increase =>
                    $"GREATEST(({measure.Expression}) - LAG({measure.Expression}) OVER w, 0)::float8",
                FirstResponderMeasureKind.AgeSeconds => $"({measure.Expression})",
                _ => $"({measure.Expression})::float8"
            };
        }

        private static string Reduce(FirstResponderMeasure measure, int index)
        {
            var value = $"\"V{index}\"";

            return measure.Kind switch
            {
                FirstResponderMeasureKind.Count => "COUNT(*)::float8",
                FirstResponderMeasureKind.CountWhere => $"SUM({value})::float8",
                FirstResponderMeasureKind.Maximum => $"MAX({value})",
                FirstResponderMeasureKind.Minimum => $"MIN({value})",
                FirstResponderMeasureKind.Mean => $"AVG({value})",
                FirstResponderMeasureKind.Sum => $"SUM({value})",
                FirstResponderMeasureKind.Latest => $"(MAX({value}) FILTER (WHERE \"Latest\" = 1))",
                FirstResponderMeasureKind.Increase => $"SUM({value})",
                FirstResponderMeasureKind.AgeSeconds =>
                    $"EXTRACT(EPOCH FROM @To::timestamp - MAX({value}))::float8",
                _ => "NULL::float8"
            };
        }
    }
}