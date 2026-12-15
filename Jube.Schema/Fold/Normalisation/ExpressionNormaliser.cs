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

using System.Text.Json.Nodes;

namespace Jube.Schema.Fold.Normalisation
{
    public static class ExpressionNormaliser
    {
        private const string Prefix = "SELECT ";

        public static string Normalise(string? expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
            {
                return string.Empty;
            }

            var parsed = PgSqlParser.Parser.Parse(Prefix + expression);

            if (parsed.Error != null || parsed.Value == null)
            {
                return "unparseable:" + Squash(expression);
            }

            var value = parsed.Value.Stmts[0].Stmt.SelectStmt?.TargetList.FirstOrDefault()?.ResTarget?.Val;

            if (value == null)
            {
                return "unparseable:" + Squash(expression);
            }

            var node = JsonNode.Parse(value.ToString());

            return Rewrite(node)?.ToJsonString() ?? string.Empty;
        }

        public static string Squash(string text)
        {
            return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                .ToLowerInvariant();
        }

        private static JsonNode? Rewrite(JsonNode? node)
        {
            return node switch
            {
                JsonArray array => new JsonArray([.. array.Select(Rewrite)]),
                JsonObject obj => RewriteObject(obj),
                _ => node?.DeepClone()
            };
        }

        private static JsonNode? RewriteObject(JsonObject obj)
        {
            if (obj.TryGetPropertyValue("TypeCast", out var cast) && cast is JsonObject castObject)
            {
                return IsEpochTimestamp(castObject) ? EpochConstant() : Rewrite(castObject["arg"]);
            }

            if (obj.TryGetPropertyValue("A_Expr", out var expression) && expression is JsonObject expr &&
                (string?)expr["kind"] is "AEXPR_IN")
            {
                return InList(expr);
            }

            var result = new JsonObject();

            foreach (var property in obj)
            {
                if (property.Key == "location")
                {
                    continue;
                }

                result[property.Key] = property.Key == "funcname"
                    ? StripCatalogue(property.Value)
                    : Rewrite(property.Value);
            }

            return result;
        }

        private static bool IsEpochTimestamp(JsonObject cast)
        {
            var names = cast["typeName"]?["names"] as JsonArray;

            var last = (string?)names?.LastOrDefault()?["String"]?["sval"];

            return last == "timestamp" && (string?)cast["arg"]?["A_Const"]?["sval"]?["sval"] == "epoch";
        }

        private static JsonObject EpochConstant()
        {
            return new JsonObject
            {
                ["A_Const"] = new JsonObject
                {
                    ["sval"] = new JsonObject { ["sval"] = "1970-01-01 00:00:00" }
                }
            };
        }

        private static JsonNode? StripCatalogue(JsonNode? names)
        {
            if (names is not JsonArray array)
            {
                return Rewrite(names);
            }

            var kept = array.Where((n, i) =>
                !(i == 0 && array.Count > 1 && (string?)n?["String"]?["sval"] == "pg_catalog")).Select(Rewrite);

            return new JsonArray([.. kept]);
        }

        private static JsonObject InList(JsonObject expr)
        {
            var negated = (string?)expr["name"]?[0]?["String"]?["sval"] == "<>";

            var rewritten = new JsonObject
            {
                ["kind"] = negated ? "AEXPR_OP_ALL" : "AEXPR_OP_ANY",
                ["name"] = Rewrite(expr["name"]),
                ["lexpr"] = Rewrite(expr["lexpr"]),
                ["rexpr"] = new JsonObject
                {
                    ["A_ArrayExpr"] = new JsonObject
                    {
                        ["elements"] = Rewrite(expr["rexpr"]?["List"]?["items"])
                    }
                }
            };

            return new JsonObject { ["A_Expr"] = rewritten };
        }
    }
}