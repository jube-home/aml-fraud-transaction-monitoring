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

    public static class ExtractionStepSql
    {
        public static string Apply(string step, string value, string[] operands, Func<object, string> bind)
        {
            var first = operands.Length > 0 ? "s.o0" : null;
            var second = operands.Length > 1 ? "s.o1" : null;
            var body = step switch
            {
                "add" => ExtractionSql.Bounded($"s.v + {first}"),
                "subtract" => ExtractionSql.Bounded($"s.v - {first}"),
                "multiply" => ExtractionSql.Bounded($"s.v * {first}"),
                "divide" => ExtractionSql.Bounded($"(s.v + 0.00000000000000000000) / nullif({first}, 0)"),
                "percent_of" => ExtractionSql.Bounded(
                    $"(100 * s.v + 0.00000000000000000000) / nullif({first}, 0)"),
                "absolute" => ExtractionSql.Bounded("abs(s.v)"),
                "round" => ExtractionSql.Bounded(
                    $"case when abs(mod(s.v * power(10::numeric, {first}::int)::bigint, 1)) = 0.5 " +
                    $"then round(s.v * power(10::numeric, {first}::int)::bigint / 2) * 2 / " +
                    $"power(10::numeric, {first}::int)::bigint else round(s.v, {first}::int) end"),
                "min_with" => ExtractionSql.Bounded($"case when {first} is not null then least(s.v, {first}) end"),
                "max_with" => ExtractionSql.Bounded($"case when {first} is not null then greatest(s.v, {first}) end"),
                "clamp" => ExtractionSql.Bounded(
                    $"case when {first} is null or {second} is null then null when s.v < {first} then {first} " +
                    $"when s.v > {second} then {second} else s.v end"),
                "from_minor_units" => ExtractionSql.Bounded(
                    $"(s.v + 0.00000000000000000000) / power(10::numeric, {first}::int)::bigint"),
                "upper" => "upper(s.v)",
                "lower" => "lower(s.v)",
                "trim" => $"btrim(s.v, {bind(ExtractionStepEvaluator.TrimCharacters)}::text)",
                "left" => $"left(s.v, {first}::int)",
                "right" => $"right(s.v, {first}::int)",
                "keep_last" => $"case when length(s.v) <= {first}::int then s.v " +
                               $"else regexp_replace(left(s.v, length(s.v) - {first}::int), '.', '*', 'g') || " +
                               $"right(s.v, {first}::int) end",
                "replace" => $"replace(s.v, {first}, {second})",
                "length" => "length(s.v)::numeric",
                "start_of_day" => "date_trunc('day', s.v)",
                "start_of_month" => "date_trunc('month', s.v)",
                "start_of_year" => "date_trunc('year', s.v)",
                "hour_of_day" => "extract(hour from s.v)::numeric",
                "day_of_week" => "extract(dow from s.v)::numeric",
                "days_between" => ExtractionSql.Bounded(
                    $"(extract(epoch from ({first} - s.v)) + 0.00000000000000000000) / 86400"),
                "hours_between" => ExtractionSql.Bounded(
                    $"(extract(epoch from ({first} - s.v)) + 0.00000000000000000000) / 3600"),
                _ => "null"
            };

            var columns = string.Concat(operands.Select((operand, index) => $", {operand} as o{index}"));

            return $"(select {body} from (select {value} as v{columns}) s)";
        }
    }
}