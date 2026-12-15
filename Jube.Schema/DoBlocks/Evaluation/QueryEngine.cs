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

using System.Text.Json;
using Jube.Schema.DoBlocks.Exceptions;
using Jube.Schema.DoBlocks.Values;

namespace Jube.Schema.DoBlocks.Evaluation
{
    internal static class QueryEngine
    {
        private static readonly string[] unsupported =
        [
            "distinctClause", "intoClause", "groupClause", "havingClause", "windowClause", "valuesLists",
            "sortClause", "limitOffset", "lockingClause", "withClause", "larg", "rarg"
        ];

        public static QueryResult Run(JsonElement select, EvaluationScope outer)
        {
            if (select.TryGetProperty("op", out var setOperation) && setOperation.GetString() != "SETOP_NONE")
            {
                throw new NotEvaluableException("Set operations are not supported");
            }

            foreach (var clause in unsupported)
            {
                if (select.TryGetProperty(clause, out _))
                {
                    throw new NotEvaluableException("The query clause " + clause + " is not supported");
                }
            }

            var scope = outer.Child();
            var sources = new List<QuerySource>();
            var conditions = new List<JsonElement>();

            if (select.TryGetProperty("fromClause", out var from))
            {
                foreach (var item in from.EnumerateArray())
                {
                    Flatten(item, scope, sources, conditions);
                }
            }

            if (select.TryGetProperty("whereClause", out var where))
            {
                conditions.Add(where);
            }

            var conjuncts = new List<JsonElement>();

            foreach (var condition in conditions)
            {
                Split(condition, conjuncts);
            }

            var levelled = conjuncts.Select(c => new QueryConjunct(c, LevelOf(c, sources))).ToList();

            var limit = Limit(select);
            var targets = select.GetProperty("targetList").EnumerateArray().Select(t => t.GetProperty("ResTarget"))
                .ToList();
            var columns = targets.Select(Name).ToList();
            var rows = new List<object?[]>();
            var indexes = new Dictionary<(int Level, int Column), Dictionary<object, List<object?[]>>>();

            Enumerate(0, sources, levelled, scope, targets, rows, limit, indexes);

            return new QueryResult(columns, rows);
        }

        private static void Enumerate(int level, List<QuerySource> sources, List<QueryConjunct> conjuncts,
            EvaluationScope scope, List<JsonElement> targets, List<object?[]> rows, long? limit,
            Dictionary<(int Level, int Column), Dictionary<object, List<object?[]>>> indexes)
        {
            if (limit.HasValue && rows.Count >= limit.Value)
            {
                return;
            }

            var evaluator = new ExpressionEvaluator(scope);

            if (level == 0)
            {
                if (conjuncts.Where(c => c.Level < 0).Any(constant => !IsTrue(evaluator.Evaluate(constant.Expression))))
                {
                    return;
                }
            }

            if (level == sources.Count)
            {
                rows.Add([.. targets.Select(t => evaluator.Evaluate(t.GetProperty("val")))]);

                return;
            }

            var source = sources[level];

            foreach (var row in Candidates(level, source, sources, conjuncts, evaluator, indexes))
            {
                scope.Bindings[source.Alias] = new RowBinding(source.Table, row);

                var passes = conjuncts.Where(c => c.Level == level)
                    .All(conjunct => IsTrue(evaluator.Evaluate(conjunct.Expression)));

                if (passes)
                {
                    Enumerate(level + 1, sources, conjuncts, scope, targets, rows, limit, indexes);
                }

                scope.Bindings.Remove(source.Alias);

                if (limit.HasValue && rows.Count >= limit.Value)
                {
                    return;
                }
            }
        }

        private static IEnumerable<object?[]> Candidates(int level, QuerySource source, List<QuerySource> sources,
            List<QueryConjunct> conjuncts, ExpressionEvaluator evaluator,
            Dictionary<(int Level, int Column), Dictionary<object, List<object?[]>>> indexes)
        {
            foreach (var conjunct in conjuncts.Where(c => c.Level == level))
            {
                var key = IndexableEquality(conjunct.Expression, level, source, sources);

                if (key == null)
                {
                    continue;
                }

                var (column, other) = key.Value;

                if (!indexes.TryGetValue((level, column), out var index))
                {
                    index = [];

                    foreach (var row in source.Table.Rows)
                    {
                        var value = Normalise(row[column]);

                        if (value == null)
                        {
                            continue;
                        }

                        if (!index.TryGetValue(value, out var list))
                        {
                            list = [];
                            index[value] = list;
                        }

                        list.Add(row);
                    }

                    indexes[(level, column)] = index;
                }

                var wanted = Normalise(evaluator.Evaluate(other));

                return wanted != null && index.TryGetValue(wanted, out var found) ? found : [];
            }

            return source.Table.Rows;
        }

        private static (int Column, JsonElement Other)? IndexableEquality(JsonElement expression, int level,
            QuerySource source, List<QuerySource> sources)
        {
            if (!expression.TryGetProperty("A_Expr", out var comparison) ||
                comparison.GetProperty("kind").GetString() != "AEXPR_OP" ||
                comparison.GetProperty("name")[0].GetProperty("String").GetProperty("sval").GetString() != "=")
            {
                return null;
            }

            foreach (var (mine, other) in new[] { ("lexpr", "rexpr"), ("rexpr", "lexpr") })
            {
                var candidate = comparison.GetProperty(mine);

                if (!candidate.TryGetProperty("ColumnRef", out var reference))
                {
                    continue;
                }

                var fields = Fields(reference);

                var column = fields.Count == 2 && fields[0] == source.Alias
                    ? source.Table.Position(fields[1])
                    : fields.Count == 1 && OnlySourceWith(sources, fields[0]) == level
                        ? source.Table.Position(fields[0])
                        : -1;

                if (column < 0)
                {
                    continue;
                }

                var rest = comparison.GetProperty(other);

                if (LevelOf(rest, sources) < level && !ContainsSubLink(rest))
                {
                    return (column, rest);
                }
            }

            return null;
        }

        private static object? Normalise(object? value)
        {
            return value switch
            {
                PlRegclass regclass => regclass.Oid,
                _ => value
            };
        }

        private static bool IsTrue(object? value)
        {
            return value is true;
        }

        private static long? Limit(JsonElement select)
        {
            if (!select.TryGetProperty("limitCount", out var count))
            {
                return null;
            }

            if (!count.TryGetProperty("A_Const", out var constant) || !constant.TryGetProperty("ival", out var integer))
            {
                throw new NotEvaluableException("LIMIT must be a whole number");
            }

            return integer.TryGetProperty("ival", out var number) ? number.GetInt64() : 0;
        }

        private static string Name(JsonElement target)
        {
            if (target.TryGetProperty("name", out var alias))
            {
                return alias.GetString()!;
            }

            var value = target.GetProperty("val");

            if (value.TryGetProperty("ColumnRef", out var reference))
            {
                return Fields(reference).Last();
            }

            if (value.TryGetProperty("FuncCall", out var call))
            {
                return call.GetProperty("funcname").EnumerateArray().Last().GetProperty("String").GetProperty("sval")
                    .GetString()!;
            }

            return "?column?";
        }

        private static void Flatten(JsonElement item, EvaluationScope scope, List<QuerySource> sources,
            List<JsonElement> conditions)
        {
            if (item.TryGetProperty("RangeVar", out var range))
            {
                var schema = range.TryGetProperty("schemaname", out var s) ? s.GetString() : null;
                var name = range.GetProperty("relname").GetString()!;

                var alias = range.TryGetProperty("alias", out var a) ? a.GetProperty("aliasname").GetString()! : name;

                if (sources.Any(x => x.Alias == alias))
                {
                    throw new NotEvaluableException("The table alias " + alias + " is used twice");
                }

                sources.Add(new QuerySource(alias, scope.Catalogue.Table(schema, name)));

                return;
            }

            if (!item.TryGetProperty("JoinExpr", out var join))
            {
                throw new NotEvaluableException("The FROM item is not a table or an inner join");
            }

            if (join.GetProperty("jointype").GetString() != "JOIN_INNER" || join.TryGetProperty("usingClause", out _) ||
                join.TryGetProperty("isNatural", out _) || !join.TryGetProperty("quals", out var quals))
            {
                throw new NotEvaluableException("Only inner joins with an ON condition are supported");
            }

            Flatten(join.GetProperty("larg"), scope, sources, conditions);
            Flatten(join.GetProperty("rarg"), scope, sources, conditions);
            conditions.Add(quals);
        }

        private static void Split(JsonElement condition, List<JsonElement> conjuncts)
        {
            if (condition.TryGetProperty("BoolExpr", out var expression) &&
                expression.GetProperty("boolop").GetString() == "AND_EXPR")
            {
                foreach (var argument in expression.GetProperty("args").EnumerateArray())
                {
                    Split(argument, conjuncts);
                }

                return;
            }

            conjuncts.Add(condition);
        }

        private static int LevelOf(JsonElement expression, List<QuerySource> sources)
        {
            if (ContainsSubLink(expression))
            {
                return sources.Count - 1;
            }

            var level = -1;

            foreach (var reference in References(expression))
            {
                var fields = Fields(reference);

                switch (fields.Count)
                {
                    case 2:
                    {
                        var index = sources.FindIndex(s => s.Alias == fields[0]);

                        level = Math.Max(level, index);
                        break;
                    }
                    case 1:
                        level = Math.Max(level, OnlySourceWith(sources, fields[0]));
                        break;
                }
            }

            return level;
        }

        private static int OnlySourceWith(List<QuerySource> sources, string column)
        {
            var matches = sources.Select((s, i) => (s, i)).Where(p => p.s.Table.Position(column) >= 0).ToList();

            return matches.Count switch
            {
                0 => -1,
                1 => matches[0].i,
                _ => throw new NotEvaluableException("The column " + column + " is ambiguous")
            };
        }

        private static List<string> Fields(JsonElement reference)
        {
            return
            [
                .. reference.GetProperty("fields").EnumerateArray().Select(f =>
                    f.TryGetProperty("String", out var text)
                        ? text.GetProperty("sval").GetString()!
                        : throw new NotEvaluableException("A column reference with a star is not supported"))
            ];
        }

        private static bool ContainsSubLink(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.Array => element.EnumerateArray().Any(ContainsSubLink),
                JsonValueKind.Object => element.EnumerateObject()
                    .Any(p => p.Name == "SubLink" || ContainsSubLink(p.Value)),
                _ => false
            };
        }

        private static IEnumerable<JsonElement> References(JsonElement element)
        {
            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (element.ValueKind)
            {
                case JsonValueKind.Array:
                    foreach (var reference in element.EnumerateArray().SelectMany(References))
                    {
                        yield return reference;
                    }

                    break;
                case JsonValueKind.Object:
                    foreach (var property in element.EnumerateObject())
                    {
                        if (property.Name == "ColumnRef")
                        {
                            yield return property.Value;
                        }
                        else
                        {
                            foreach (var reference in References(property.Value))
                            {
                                yield return reference;
                            }
                        }
                    }

                    break;
            }
        }
    }
}