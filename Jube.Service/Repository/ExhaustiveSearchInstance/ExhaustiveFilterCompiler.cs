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

using Jube.Engine.Exhaustive.Utilities.QueryBuilder;
using Jube.Engine.Exhaustive.Utilities.QueryBuilder.Models;
using Jube.Service.Repository.ExhaustiveSearchInstance.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Repository.ExhaustiveSearchInstance
{
    public static class ExhaustiveFilterCompiler
    {
        private const int MaxDepth = 10;
        private const int MaxLeaves = 200;

        private static readonly HashSet<string> operators = new(StringComparer.Ordinal)
        {
            "equal", "not_equal", "less", "less_or_equal", "greater", "greater_or_equal", "in", "not_in",
            "begins_with", "contains", "ends_with"
        };

        private static readonly JsonSerializerSettings settings = new()
        {
            DateParseHandling = DateParseHandling.None
        };

        public static ExhaustiveFilterCompilation Compile(string? filterJson,
            IReadOnlyList<CompletionSqlField> fields)
        {
            if (string.IsNullOrWhiteSpace(filterJson))
            {
                return Refused("The filter JSON is blank.");
            }

            try
            {
                var rule = JsonConvert.DeserializeObject<Rule>(filterJson, settings);

                if (rule is null)
                {
                    return Refused("The filter JSON is not an object.");
                }

                if (rule.Rules is { Count: 0 })
                {
                    return new ExhaustiveFilterCompilation(ExhaustiveFilterOutcome.Empty, null, null, null);
                }

                var leaves = 0;
                var problem = Inspect(rule, 1, ref leaves);

                if (problem is not null)
                {
                    return Refused(problem);
                }

                var parser = ParserJsonToSqlEntityAnalysisModel.CreateForFields(rule, fields);

                return new ExhaustiveFilterCompilation(ExhaustiveFilterOutcome.Compiled, parser.Sql,
                    JsonConvert.SerializeObject(parser.Tokens), null);
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException
                                           or OverflowException or ArgumentException)
            {
                return Refused(ex.Message);
            }
        }

        private static string? Inspect(Rule? rule, int depth, ref int leaves)
        {
            if (rule is null)
            {
                return "A rule is null.";
            }

            if (rule.Rules is not null)
            {
                if (depth > MaxDepth)
                {
                    return "The filter is nested too deeply.";
                }

                if (rule.Rules.Count == 0)
                {
                    return "A rule group is empty.";
                }

                foreach (var child in rule.Rules)
                {
                    var problem = Inspect(child, depth + 1, ref leaves);

                    if (problem is not null)
                    {
                        return problem;
                    }
                }

                return null;
            }

            if (++leaves > MaxLeaves)
            {
                return "The filter has too many rules.";
            }

            if (string.IsNullOrWhiteSpace(rule.Id) || rule.Value is null || rule.Value.Type == JTokenType.Null)
            {
                return "A rule has no field or no value.";
            }

            if (rule.Operator is null || !operators.Contains(rule.Operator))
            {
                return "A rule uses an operator that is not available.";
            }

            rule.Field ??= rule.Id;

            return null;
        }

        private static ExhaustiveFilterCompilation Refused(string reason)
        {
            return new ExhaustiveFilterCompilation(ExhaustiveFilterOutcome.Refused, null, null, reason);
        }
    }
}
