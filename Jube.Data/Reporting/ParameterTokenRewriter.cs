/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Google.Protobuf;
using Google.Protobuf.Reflection;
using Jube.Data.Reporting.Check;
using PgSqlParser;

namespace Jube.Data.Reporting
{
    public static class ParameterTokenRewriter
    {
        public static IReadOnlyList<string> References(string sql)
        {
            var substitution = SqlParameterSubstitution.Apply(sql ?? string.Empty);

            return [.. RealOccurrences(substitution).Select(index => substitution.Names[index])];
        }

        public static bool Mentions(string sql, string token)
        {
            return !string.IsNullOrEmpty(sql) && ParameterReference.Pattern.Matches(sql)
                .Any(match => string.Equals(match.Groups["name"].Value, token, StringComparison.OrdinalIgnoreCase));
        }

        public static string Rewrite(string sql, string from, string to)
        {
            var substitution = SqlParameterSubstitution.Apply(sql);
            var real = RealOccurrences(substitution);
            var builder = new StringBuilder(sql);

            foreach (var index in real.OrderByDescending(index => index))
            {
                if (!string.Equals(substitution.Names[index], from, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var replacement = substitution.Replacements[index];
                var start = replacement.OriginalStart + ParameterReference.Prefix.Length;

                builder.Remove(start, replacement.OriginalLength - ParameterReference.Prefix.Length)
                    .Insert(start, to);
            }

            var rewritten = builder.ToString();

            Verify(sql, rewritten, [.. real.Select(index => substitution.Names[index])], from, to);

            return rewritten;
        }

        private static void Verify(string sql, string rewritten, IReadOnlyList<string> before, string from, string to)
        {
            var expected = before
                .Select(name => string.Equals(name, from, StringComparison.OrdinalIgnoreCase) ? to : name)
                .ToList();

            var after = References(rewritten);

            if (!after.SequenceEqual(expected, StringComparer.Ordinal))
            {
                throw new InvalidOperationException("The rewritten SQL does not reference the expected parameters.");
            }

            if (!PassesSelectOnly(sql))
            {
                return;
            }

            if (!PassesSelectOnly(rewritten))
            {
                throw new InvalidOperationException("The rewritten SQL is no longer a single SELECT statement.");
            }
        }

        private static bool PassesSelectOnly(string sql)
        {
            try
            {
                PostgresSqlValidator.AssertSelectOnly(sql, true);

                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private static List<int> RealOccurrences(SqlParameterSubstitution substitution)
        {
            if (substitution.Names.Count == 0)
            {
                return [];
            }

            Result<ParseResult> parsed;

            try
            {
                parsed = Parser.Parse(substitution.Text);
            }
            catch (InvalidProtocolBufferException)
            {
                throw new InvalidOperationException("The SQL statement is nested too deeply.");
            }

            if (parsed.Error is not null)
            {
                throw new InvalidOperationException("The SQL statement could not be parsed.");
            }

            var numbers = new List<int>();

            foreach (var statement in parsed.Value.Stmts)
            {
                CollectParameterNumbers(statement, numbers);
            }

            if (numbers.Any(number => number < 1 || number > substitution.Names.Count) ||
                numbers.Count != numbers.Distinct().Count())
            {
                throw new InvalidOperationException("The SQL statement mixes positional and named parameters.");
            }

            return [.. numbers.Select(number => number - 1).Order()];
        }

        private static void CollectParameterNumbers(IMessage root, List<int> numbers)
        {
            var pending = new Stack<IMessage>();
            pending.Push(root);

            while (pending.Count > 0)
            {
                var message = pending.Pop();

                if (message is ParamRef reference)
                {
                    numbers.Add(reference.Number);

                    continue;
                }

                foreach (var field in message.Descriptor.Fields.InFieldNumberOrder())
                {
                    if (field.FieldType != FieldType.Message)
                    {
                        continue;
                    }

                    var value = field.Accessor.GetValue(message);

                    if (field.IsRepeated)
                    {
                        if (value is not IEnumerable items)
                        {
                            continue;
                        }

                        foreach (var item in items)
                        {
                            if (item is IMessage child)
                            {
                                pending.Push(child);
                            }
                        }

                        continue;
                    }

                    if (value is IMessage single)
                    {
                        pending.Push(single);
                    }
                }
            }
        }
    }
}