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

using System.Globalization;
using System.Text.Json;
using Jube.Schema.DoBlocks.Exceptions;
using Jube.Schema.DoBlocks.Functions;
using Jube.Schema.DoBlocks.Values;

namespace Jube.Schema.DoBlocks.Evaluation
{
    internal sealed class ExpressionEvaluator(EvaluationScope scope)
    {
        public object? Evaluate(JsonElement node)
        {
            var property = node.EnumerateObject().First();
            var value = property.Value;

            return property.Name switch
            {
                "A_Const" => Constant(value),
                "ColumnRef" => Column(value),
                "TypeCast" => Cast(value),
                "FuncCall" => Function(value),
                "A_Expr" => Operator(value),
                "BoolExpr" => Boolean(value),
                "NullTest" => NullTest(value),
                "SubLink" => SubLink(value),
                "CoalesceExpr" => Arguments(value).FirstOrDefault(a => a != null),
                "MinMaxExpr" => MinMax(value),
                "SQLValueFunction" => value.GetProperty("op").GetString() == "SVFOP_CURRENT_SCHEMA"
                    ? "public"
                    : throw new NotEvaluableException(ClockMessage(value.GetProperty("op").GetString()!)),
                "A_ArrayExpr" => new PlArray([.. value.GetProperty("elements").EnumerateArray().Select(Evaluate)]),
                _ => throw new NotEvaluableException("The expression node " + property.Name + " is not supported")
            };
        }

        private static object? Constant(JsonElement value)
        {
            if (value.TryGetProperty("isnull", out _))
            {
                return null;
            }

            if (value.TryGetProperty("sval", out var text))
            {
                return text.TryGetProperty("sval", out var characters) ? characters.GetString() : string.Empty;
            }

            if (value.TryGetProperty("ival", out var integer))
            {
                return integer.TryGetProperty("ival", out var number) ? number.GetInt64() : 0L;
            }

            if (value.TryGetProperty("fval", out var real))
            {
                return double.Parse(real.GetProperty("fval").GetString()!, CultureInfo.InvariantCulture);
            }

            if (value.TryGetProperty("boolval", out var flag))
            {
                return flag.TryGetProperty("boolval", out var truth) && truth.GetBoolean();
            }

            throw new NotEvaluableException("The constant is of a kind the model does not support");
        }

        private object? Column(JsonElement value)
        {
            var fields = value.GetProperty("fields").EnumerateArray().Select(f =>
                f.TryGetProperty("String", out var text)
                    ? text.GetProperty("sval").GetString()!
                    : throw new NotEvaluableException("A column reference with a star is not supported")).ToList();

            return fields.Count switch
            {
                1 => Unqualified(fields[0]),
                2 => Qualified(fields[0], fields[1]),
                _ => throw new NotEvaluableException("A column reference of " + fields.Count +
                                                     " parts is not supported")
            };
        }

        private object? Unqualified(string name)
        {
            for (var current = scope; current != null; current = current.Parent)
            {
                var matches = current.Bindings.Values.Where(b => b.Table.Position(name) >= 0).ToList();

                switch (matches.Count)
                {
                    case > 1:
                        throw new NotEvaluableException("The column " + name + " is ambiguous");
                    case 1:
                        return matches[0].Row[matches[0].Table.Position(name)];
                }
            }

            return Variable(name);
        }

        private object? Qualified(string qualifier, string name)
        {
            for (var current = scope; current != null; current = current.Parent)
            {
                if (!current.Bindings.TryGetValue(qualifier, out var binding))
                {
                    continue;
                }

                var position = binding.Table.Position(name);

                return position < 0
                    ? throw new NotEvaluableException(
                        $"The column {qualifier}.{name} is not modelled for {binding.Table.Name}")
                    : binding.Row[position];
            }

            var variable = Variable(qualifier);

            if (variable is PlRecord record && record.TryGet(name, out var field))
            {
                return field;
            }

            throw new NotEvaluableException($"The name {qualifier}.{name} is not a known column or record field");
        }

        private object? Variable(string name)
        {
            if (!scope.Variables.TryGetValue(name, out var value))
            {
                throw new NotEvaluableException("The name " + name + " is not a known column or variable");
            }

            if (value is PlUnknown unknown)
            {
                throw new NotEvaluableException("The variable " + name + " holds a value the model does not compute (" +
                                                unknown.Reason + ")");
            }

            return value;
        }

        private object? Cast(JsonElement value)
        {
            var argument = Evaluate(value.GetProperty("arg"));

            var type = value.GetProperty("typeName").GetProperty("names").EnumerateArray()
                .Select(n => n.GetProperty("String").GetProperty("sval").GetString()!).Last();

            if (argument == null)
            {
                return null;
            }

            return type switch
            {
                "regclass" => Regclass(argument, true),
                "text" or "varchar" or "name" => PostgresValues.ToText(argument),
                "int4" or "integer" or "int" or "int8" or "bigint" => Integer(argument),
                _ => throw new NotEvaluableException("A cast to " + type + " is not supported")
            };
        }

        private static long Integer(object value)
        {
            return value switch
            {
                long number => number,
                string text when long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                    => parsed,
                _ => throw new NotEvaluableException("The value cannot be cast to an integer")
            };
        }

        private PlRegclass? Regclass(object argument, bool mustExist)
        {
            if (argument is PlRegclass already)
            {
                return already;
            }

            if (argument is not string text)
            {
                throw new NotEvaluableException("Only text is cast to regclass");
            }

            var (schema, name) = QualifiedNameParser.Parse(text);

            var resolved = scope.Catalogue.Resolve(schema, name);

            if (resolved == null && mustExist)
            {
                throw new NotEvaluableException($"The relation {text} does not exist in the model at this point");
            }

            return resolved;
        }

        private object? Function(JsonElement value)
        {
            var names = value.GetProperty("funcname").EnumerateArray()
                .Select(n => n.GetProperty("String").GetProperty("sval").GetString()!).ToList();

            if (names is ["pg_catalog", _])
            {
                names.RemoveAt(0);
            }

            if (names.Count != 1)
            {
                throw new NotEvaluableException("The function " + string.Join(".", names) + " is not supported");
            }

            var arguments = value.TryGetProperty("args", out var list)
                ? list.EnumerateArray().Select(Evaluate).ToList()
                : [];

            return names[0] switch
            {
                "format" => Format(arguments),
                "replace" => Strict(arguments, 3, a => Text(a[1]).Length == 0
                    ? Text(a[0])
                    : Text(a[0]).Replace(Text(a[1]), Text(a[2]), StringComparison.Ordinal)),
                "regexp_replace" => RegexpReplace(arguments),
                "left" => Strict(arguments, 2, a => Left(Text(a[0]), Number(a[1]))),
                "lower" => Strict(arguments, 1, a => Text(a[0]).ToLowerInvariant()),
                "upper" => Strict(arguments, 1, a => Text(a[0]).ToUpperInvariant()),
                "position" => Strict(arguments, 2, a => (long)(Text(a[1]).Length == 0
                    ? 1
                    : Text(a[0]).IndexOf(Text(a[1]), StringComparison.Ordinal) + 1)),
                "to_regclass" => Strict(arguments, 1, a => Regclass(Text(a[0]), false)),
                "col_description" => Strict(arguments, 2, a => ColumnDescription(a[0], Number(a[1]))),
                "current_schema" => "public",
                "now" or "clock_timestamp" or "statement_timestamp" or "transaction_timestamp" or "timeofday"
                    or "random" or "gen_random_uuid" => throw new NotEvaluableException(ClockMessage(names[0])),
                _ => throw new NotEvaluableException("The function " + names[0] + " is not supported")
            };
        }

        private static string ClockMessage(string name)
        {
            return "The function " + name + " depends on the clock or on chance, so the model never computes it";
        }

        private static string Text(object? value)
        {
            return value as string ?? throw new NotEvaluableException("A text value was expected");
        }

        private static long Number(object? value)
        {
            return value switch
            {
                long number => number,
                PlRegclass regclass => regclass.Oid,
                _ => throw new NotEvaluableException("A whole number was expected")
            };
        }

        // ReSharper disable once ParameterOnlyUsedForPreconditionCheck.Local
        private static object? Strict(List<object?> arguments, int count, Func<object?[], object?> body)
        {
            if (arguments.Count != count)
            {
                throw new NotEvaluableException("The function was called with " + arguments.Count + " arguments");
            }

            return arguments.Any(a => a == null) ? null : body([.. arguments]);
        }

        private static string Left(string text, long count)
        {
            if (count >= 0)
            {
                return text.Length <= count ? text : text[..(int)count];
            }

            var keep = text.Length + (int)count;

            return keep <= 0 ? string.Empty : text[..keep];
        }

        private static string? Format(List<object?> arguments)
        {
            if (arguments.Count == 0)
            {
                throw new NotEvaluableException("format() was called without a format string");
            }

            return arguments[0] == null ? null : PostgresFormat.Format(Text(arguments[0]), [.. arguments.Skip(1)]);
        }

        private static string? RegexpReplace(List<object?> arguments)
        {
            if (arguments.Count is not (3 or 4))
            {
                throw new NotEvaluableException("regexp_replace was called with " + arguments.Count + " arguments");
            }

            if (arguments.Take(3).Any(a => a == null))
            {
                return null;
            }

            return PostgresRegex.Replace(Text(arguments[0]), Text(arguments[1]), Text(arguments[2]),
                arguments.Count == 4 ? Text(arguments[3]) : null);
        }

        private object? ColumnDescription(object? relation, long number)
        {
            var oid = Number(relation);

            return scope.Catalogue.Table(null, "pg_description").Rows
                .Where(row => (long)row[0]! == oid && (long)row[2]! == number)
                .Select(row => row[3])
                .FirstOrDefault();
        }

        private List<object?> Arguments(JsonElement value)
        {
            return [.. value.GetProperty("args").EnumerateArray().Select(Evaluate)];
        }

        private object? MinMax(JsonElement value)
        {
            var numbers = Arguments(value).Where(a => a != null).Select(Number).ToList();

            if (numbers.Count == 0)
            {
                return null;
            }

            return value.GetProperty("op").GetString() == "IS_GREATEST" ? numbers.Max() : numbers.Min();
        }

        private object? NullTest(JsonElement value)
        {
            var argument = Evaluate(value.GetProperty("arg"));

            return value.GetProperty("nulltesttype").GetString() == "IS_NULL" ? argument == null : argument != null;
        }

        private object? SubLink(JsonElement value)
        {
            var type = value.GetProperty("subLinkType").GetString();

            var result = QueryEngine.Run(value.GetProperty("subselect").GetProperty("SelectStmt"), scope);

            switch (type)
            {
                case "EXISTS_SUBLINK":
                    return result.Rows.Count > 0;
                case "EXPR_SUBLINK":
                    if (result.Columns.Count != 1)
                    {
                        throw new NotEvaluableException("A scalar subquery must return one column");
                    }

                    return result.Rows.Count switch
                    {
                        0 => null,
                        1 => result.Rows[0][0],
                        _ => throw new NotEvaluableException("A scalar subquery returned more than one row")
                    };
                default:
                    throw new NotEvaluableException("A sublink of type " + type + " is not supported");
            }
        }

        private object? Boolean(JsonElement value)
        {
            var operation = value.GetProperty("boolop").GetString();
            var arguments = value.GetProperty("args").EnumerateArray().ToList();

            if (operation == "NOT_EXPR")
            {
                var inner = Evaluate(arguments[0]);

                return inner == null ? null : !Truth(inner);
            }

            var andOperation = operation == "AND_EXPR";
            var sawNull = false;
            NotEvaluableException? failure = null;

            foreach (var argument in arguments)
            {
                object? result;

                try
                {
                    result = Evaluate(argument);
                }
                catch (NotEvaluableException exception)
                {
                    failure ??= exception;

                    continue;
                }

                if (result == null)
                {
                    sawNull = true;
                }
                else if (Truth(result) != andOperation)
                {
                    return !andOperation;
                }
            }

            if (failure != null)
            {
                throw failure;
            }

            return sawNull ? null : andOperation;
        }

        private static bool Truth(object value)
        {
            return value is bool flag ? flag : throw new NotEvaluableException("A boolean was expected");
        }

        private object? Operator(JsonElement value)
        {
            var kind = value.GetProperty("kind").GetString();
            var name = value.GetProperty("name").EnumerateArray().Last().GetProperty("String").GetProperty("sval")
                .GetString()!;

            if (kind == "AEXPR_IN")
            {
                return In(value, name);
            }

            var left = Evaluate(value.GetProperty("lexpr"));
            var right = Evaluate(value.GetProperty("rexpr"));

            if (left == null || right == null)
            {
                return null;
            }

            if (kind == "AEXPR_LIKE")
            {
                var matched = PostgresLike.IsMatch(Text(left), Text(right));

                return name == "!~~" ? !matched : matched;
            }

            if (kind != "AEXPR_OP")
            {
                throw new NotEvaluableException("The operator kind " + kind + " is not supported");
            }

            return name switch
            {
                "=" => Equal(left, right),
                "<>" or "!=" => !Equal(left, right),
                "<" => Number(left) < Number(right),
                ">" => Number(left) > Number(right),
                "<=" => Number(left) <= Number(right),
                ">=" => Number(left) >= Number(right),
                "~" => PostgresRegex.IsMatch(Text(left), Text(right)),
                "!~" => !PostgresRegex.IsMatch(Text(left), Text(right)),
                "||" => PostgresValues.ToText(left) + PostgresValues.ToText(right),
                "+" => Number(left) + Number(right),
                "-" => Number(left) - Number(right),
                _ => throw new NotEvaluableException("The operator " + name + " is not supported")
            };
        }

        private object? In(JsonElement value, string name)
        {
            var left = Evaluate(value.GetProperty("lexpr"));

            if (left == null)
            {
                return null;
            }

            var members = value.GetProperty("rexpr").GetProperty("List").GetProperty("items").EnumerateArray()
                .Select(Evaluate).ToList();

            var found = members.Any(m => m != null && Equal(left, m));

            if (found)
            {
                return name != "<>";
            }

            return members.Any(m => m == null) ? null : name == "<>";
        }

        private static bool Equal(object left, object right)
        {
            return (left, right) switch
            {
                (string a, string b) => string.Equals(a, b, StringComparison.Ordinal),
                (bool a, bool b) => a == b,
                (PlRegclass a, PlRegclass b) => a.Oid == b.Oid,
                (PlRegclass a, long b) => a.Oid == b,
                (long a, PlRegclass b) => a == b.Oid,
                (long a, long b) => a == b,
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                (double a, double b) => a == b,
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                (long a, double b) => a == b,
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                (double a, long b) => a == b,
                _ => throw new NotEvaluableException("Values of different kinds cannot be compared")
            };
        }
    }
}
