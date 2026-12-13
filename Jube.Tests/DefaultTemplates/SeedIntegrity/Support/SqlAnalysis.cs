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

using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Support;

internal static partial class SqlAnalysis
{
    [GeneratedRegex("""(?:\bAS\s+)?"([^"]+)"\s*$""")]
    private static partial Regex AliasPattern();

    [GeneratedRegex(@"'(?:[^']|'')*'|@([A-Za-z_]\w*)")]
    private static partial Regex LiteralOrParameter();

    [GeneratedRegex(@"(?<![@:\w])@([A-Za-z_]\w*)")]
    private static partial Regex NamedParameter();

    [GeneratedRegex(@"(^|\.)\*$")]
    private static partial Regex StarItem();

    [GeneratedRegex(@"/\s*([A-Za-z_][\w.]*)\b(?!\s*\()")]
    private static partial Regex Denominator();

    [GeneratedRegex(@"[A-Za-z][A-Za-z']*")]
    private static partial Regex WordRun();

    public static string StripLiterals(string sql)
    {
        var builder = new StringBuilder();
        var index = 0;

        while (index < sql.Length)
        {
            if (sql[index] != '\'')
            {
                builder.Append(sql[index]);
                index++;
                continue;
            }

            builder.Append("''");
            index++;

            while (index < sql.Length)
            {
                if (sql[index] == '\'' && index + 1 < sql.Length && sql[index + 1] == '\'')
                {
                    index += 2;
                    continue;
                }

                if (sql[index] == '\'')
                {
                    index++;
                    break;
                }

                index++;
            }
        }

        return builder.ToString();
    }

    public static string PositionalForm(string sql)
    {
        var names = new List<string>();

        return LiteralOrParameter().Replace(sql, m =>
        {
            if (!m.Groups[1].Success)
            {
                return m.Value;
            }

            if (!names.Contains(m.Groups[1].Value))
            {
                names.Add(m.Groups[1].Value);
            }

            return "$" + (names.IndexOf(m.Groups[1].Value) + 1);
        });
    }

    public static IReadOnlyList<string> Parameters(string sql)
    {
        return
        [
            .. NamedParameter().Matches(StripLiterals(sql)).Select(m => m.Groups[1].Value)
                .Distinct()
        ];
    }

    public static OuterSelect Outer(string sql)
    {
        var s = StripLiterals(sql);
        var depth = 0;
        var selectStart = -1;
        var listEnd = -1;
        var order = false;
        var limit = false;
        var index = 0;
        var previous = string.Empty;

        while (index < s.Length)
        {
            var c = s[index];

            switch (c)
            {
                case '"':
                    index = s.IndexOf('"', index + 1) + 1;
                    continue;
                case '(':
                    depth++;
                    break;
                case ')':
                    depth--;
                    break;
                default:
                    if (depth == 0 && IsWordStart(s, index))
                    {
                        var end = index;

                        while (end < s.Length && (char.IsLetterOrDigit(s[end]) || s[end] == '_'))
                        {
                            end++;
                        }

                        var word = s[index..end].ToUpperInvariant();

                        switch (word)
                        {
                            case "SELECT" when selectStart < 0:
                                selectStart = end;
                                break;
                            case "FROM" when selectStart >= 0 && listEnd < 0 && previous != "DISTINCT":
                                listEnd = index;
                                break;
                            case "ORDER" when selectStart >= 0:
                                order = true;
                                break;
                            case "LIMIT" when selectStart >= 0:
                                limit = true;
                                break;
                        }

                        previous = word;
                        index = end;
                        continue;
                    }

                    break;
            }

            index++;
        }

        if (selectStart < 0)
        {
            return new OuterSelect([], [], order, limit, false);
        }

        var list = s[selectStart..(listEnd < 0 ? s.Length : listEnd)];
        var items = SplitTopLevel(list);
        var aliases = items.Select(Alias).ToList();

        return new OuterSelect(items, aliases, order, limit,
            items.Any(i => StarItem().IsMatch(i.Trim())));
    }

    public static IReadOnlyList<string> UnguardedDivisions(string sql)
    {
        var s = StripLiterals(sql);

        return
        [
            .. Denominator().Matches(s).Select(m => m.Groups[1].Value).Distinct().Where(denominator =>
                !Regex.IsMatch(s, @"NULLIF\s*\(\s*" + Regex.Escape(denominator) + @"\b") &&
                !Regex.IsMatch(s, @"\b" + Regex.Escape(denominator) + @"\s*(=\s*0|IS NULL)") &&
                !Regex.IsMatch(s, @"NULLIF\s*\([^()]*" + Regex.Escape(denominator)))
        ];
    }

    public static IReadOnlyList<string> Words(string text)
    {
        return [.. WordRun().Matches(text).Select(m => m.Value)];
    }

    private static string? Alias(string item)
    {
        var match = AliasPattern().Match(item.Trim());

        return match.Success ? match.Groups[1].Value : null;
    }

    private static List<string> SplitTopLevel(string list)
    {
        var items = new List<string>();
        var depth = 0;
        var start = 0;

        for (var i = 0; i < list.Length; i++)
        {
            switch (list[i])
            {
                case '"':
                    i = list.IndexOf('"', i + 1);
                    continue;
                case '(':
                    depth++;
                    break;
                case ')':
                    depth--;
                    break;
                case ',' when depth == 0:
                    items.Add(list[start..i].Trim());
                    start = i + 1;
                    break;
            }
        }

        items.Add(list[start..].Trim());

        return items;
    }

    private static bool IsWordStart(string s, int index)
    {
        if (!char.IsLetter(s[index]))
        {
            return false;
        }

        return index == 0 || !(char.IsLetterOrDigit(s[index - 1]) || s[index - 1] == '_' || s[index - 1] == '"' ||
                               s[index - 1] == '.');
    }
}