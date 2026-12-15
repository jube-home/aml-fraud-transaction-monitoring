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
    using Models;
    using Newtonsoft.Json.Linq;
    using QueryBuilder;

    public static class ExtractionCondition
    {
        public static bool Evaluate(ExtractionConditionGroup group, JObject json)
        {
            var parts = group.Groups.Select(nested => Evaluate(nested, json))
                .Concat(group.Rules.Select(rule => Evaluate(rule, json)));
            var result = group.Or ? parts.Any(p => p) : parts.All(p => p);

            return group.Not ? !result : result;
        }

        public static string Sql(ExtractionConditionGroup group, Func<object, string> bind, string json)
        {
            var parts = group.Groups.Select(nested => Sql(nested, bind, json))
                .Concat(group.Rules.Select(rule => Sql(rule, bind, json))).ToList();
            var joined = parts.Count == 0
                ? group.Or ? "false" : "true"
                : string.Join(group.Or ? " or " : " and ", parts);

            return group.Not ? $"(not ({joined}))" : $"({joined})";
        }

        private static bool Evaluate(ExtractionConditionRule rule, JObject json)
        {
            var value = rule.Field is null ? null : ExtractionValues.Read(json, rule.Field);

            switch (rule.Operator)
            {
                case BuilderProfile.IsNull:
                    return value is null;
                case BuilderProfile.IsNotNull:
                    return value is not null;
            }

            if (value is null || rule.Arguments.Any(a => a is null))
            {
                return false;
            }

            return rule.Operator switch
            {
                BuilderProfile.Equal => Equals(value, rule.Arguments[0]),
                BuilderProfile.NotEqual => !Equals(value, rule.Arguments[0]),
                BuilderProfile.In => rule.Arguments.Any(a => Equals(value, a)),
                BuilderProfile.Less => Compare(value, rule.Arguments[0]) < 0,
                BuilderProfile.LessOrEqual => Compare(value, rule.Arguments[0]) <= 0,
                BuilderProfile.Greater => Compare(value, rule.Arguments[0]) > 0,
                BuilderProfile.GreaterOrEqual => Compare(value, rule.Arguments[0]) >= 0,
                BuilderProfile.Between => Compare(value, rule.Arguments[0]) >= 0 &&
                                          Compare(value, rule.Arguments[1]) <= 0,
                BuilderProfile.Contains =>
                    ((string)value).Contains((string)rule.Arguments[0], StringComparison.Ordinal),
                BuilderProfile.BeginsWith => ((string)value).StartsWith((string)rule.Arguments[0],
                    StringComparison.Ordinal),
                BuilderProfile.EndsWith =>
                    ((string)value).EndsWith((string)rule.Arguments[0], StringComparison.Ordinal),
                _ => false
            };
        }

        private static int Compare(object value, object other)
        {
            return ((IComparable)value).CompareTo(other);
        }

        private static string Sql(ExtractionConditionRule rule, Func<object, string> bind, string json)
        {
            var value = rule.Field is null ? "null::text" : ExtractionSql.Field(rule.Field, bind, json);

            switch (rule.Operator)
            {
                case BuilderProfile.IsNull:
                    return $"({value} is null)";
                case BuilderProfile.IsNotNull:
                    return $"({value} is not null)";
            }

            if (rule.Field is null || rule.Arguments.Any(a => a is null))
            {
                return "false";
            }

            var arguments = rule.Arguments.Select(a => ExtractionSql.Literal(a, bind)).ToList();
            var test = rule.Operator switch
            {
                BuilderProfile.Equal => $"c.v = {arguments[0]}",
                BuilderProfile.NotEqual => $"c.v <> {arguments[0]}",
                BuilderProfile.In => $"c.v in ({string.Join(", ", arguments)})",
                BuilderProfile.Less => $"c.v < {arguments[0]}",
                BuilderProfile.LessOrEqual => $"c.v <= {arguments[0]}",
                BuilderProfile.Greater => $"c.v > {arguments[0]}",
                BuilderProfile.GreaterOrEqual => $"c.v >= {arguments[0]}",
                BuilderProfile.Between => $"c.v >= {arguments[0]} and c.v <= {arguments[1]}",
                BuilderProfile.Contains => $"strpos(c.v, {arguments[0]}) > 0",
                BuilderProfile.BeginsWith => $"starts_with(c.v, {arguments[0]})",
                BuilderProfile.EndsWith =>
                    $"right(c.v, length({arguments[0]})) = {ExtractionSql.Literal(rule.Arguments[0], bind)}",
                _ => "false"
            };

            return $"(select coalesce({test}, false) from (select {value} as v) c)";
        }
    }
}