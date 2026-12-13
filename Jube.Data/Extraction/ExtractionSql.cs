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

namespace Jube.Data.Extraction
{
    using System;
    using System.Linq;
    using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery.Models;
    using Models;

    public static class ExtractionSql
    {
        private const string Limit = "1000000000000000000";

        public static string Null(ExtractionValueType type)
        {
            return $"null::{Cast(type)}";
        }

        public static string Cast(ExtractionValueType type)
        {
            return type switch
            {
                ExtractionValueType.Number => "numeric",
                ExtractionValueType.Date => "timestamp",
                ExtractionValueType.Boolean => "boolean",
                _ => "text"
            };
        }

        public static string Literal(object value, Func<object, string> bind)
        {
            return value switch
            {
                decimal number => $"{bind(number)}::numeric",
                DateTime instant => $"{bind(DateTime.SpecifyKind(instant, DateTimeKind.Unspecified))}::timestamp",
                bool flag => $"{bind(flag)}::boolean",
                string text => $"{bind(text)}::text",
                _ => "null"
            };
        }

        public static string Bounded(string expression)
        {
            return $"(select case when abs(b.x) < {Limit} then round(b.x, {ExtractionValues.Scale}) end " +
                   $"from (select ({expression})::numeric as x) b)";
        }

        public static string Field(CaseField field, Func<object, string> bind, string json)
        {
            var segments = field.PathSegments.Select(Segment).ToArray();

            if (field.Extraction == CaseFieldExtraction.ArrayContains)
            {
                var array = $"({json} #> {bind(segments[..^1])})";

                return $"(select case when jsonb_typeof(a.v) = 'array' and jsonb_exists(a.v, {bind(segments[^1])}) " +
                       $"then true end from (select {array} as v) a)";
            }

            var value = $"({json} #> {bind(segments)})";

            if (field.Extraction == CaseFieldExtraction.Presence)
            {
                return $"(select case when jsonb_typeof(f.v) <> 'null' then true end from (select {value} as v) f)";
            }

            return $"(select {Coerce(ExtractionValues.TypeOf(field), bind)} " +
                   $"from (select r.v, jsonb_typeof(r.v) as t, r.v #>> '{{}}' as s from (select {value} as v) r) f)";
        }

        public static string Render(string expression, ExtractionValueType type)
        {
            return type switch
            {
                ExtractionValueType.Number => $"(trim_scale({expression}))::text",
                ExtractionValueType.Boolean =>
                    $"(case when {expression} then 'True' when not {expression} then 'False' end)",
                ExtractionValueType.Date =>
                    "(select rtrim(rtrim(to_char(d.x, 'YYYY-MM-DD\"T\"HH24:MI:SS.US'), '0'), '.') || 'Z' " +
                    $"from (select {expression} as x) d)",
                _ => expression
            };
        }

        private static string Segment(string segment)
        {
            return segment.StartsWith('[') && segment.EndsWith(']') ? segment[1..^1].Trim('\'') : segment;
        }

        private static string Coerce(ExtractionValueType type, Func<object, string> bind)
        {
            switch (type)
            {
                case ExtractionValueType.Number:
                    var pattern = bind(ExtractionValues.NumberPattern);

                    return "case when f.t = 'number' then " + Bounded("f.s") +
                           $" when f.t = 'string' and f.s ~ {pattern} then " + Bounded("btrim(f.s)") + " end";
                case ExtractionValueType.Date:
                    var datePattern = bind(ExtractionValues.DatePattern);

                    return $"case when f.t = 'string' and f.s ~ {datePattern} then " +
                           "(case when substr(f.s, 9, 2)::int <= extract(day from (make_date(substr(f.s, 1, 4)::int, " +
                           "substr(f.s, 6, 2)::int, 1) + interval '1 month' - interval '1 day')) then " +
                           "(case when f.s ~ '(Z|[T ].*[+-][0-9:]+)$' then (f.s::timestamptz at time zone 'UTC') " +
                           "else f.s::timestamp end) end) end";
                case ExtractionValueType.Boolean:
                    return "case when f.t = 'boolean' then f.s::boolean " +
                           "when f.t = 'number' then f.s::numeric <> 0 " +
                           "when f.t in ('object', 'array') then true " +
                           "when f.t = 'string' and lower(f.s) in ('true', '1') then true " +
                           "when f.t = 'string' and lower(f.s) in ('false', '0') then false end";
                case ExtractionValueType.Text:
                default:
                    return "case when f.t = 'string' then f.s " +
                           "when f.t = 'number' then (trim_scale(f.s::numeric))::text " +
                           "when f.t = 'boolean' then initcap(f.s) " +
                           "when f.t in ('object', 'array') then 'True' end";
            }
        }
    }
}