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
using System.Text;
using System.Text.RegularExpressions;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Support;

internal static class SqlValueTokenizer
{
    private static readonly Regex dollarTag = new(@"\G\$([A-Za-z_]\w*)?\$", RegexOptions.Compiled);

    public static (List<string> Values, int End) ReadTuple(string text, int openParenthesis)
    {
        var values = new List<string>();
        var depth = 0;
        var start = openParenthesis + 1;
        var index = openParenthesis;

        while (index < text.Length)
        {
            var c = text[index];

            if (c == '\'')
            {
                index = SkipQuoted(text, index);
                continue;
            }

            if (c == '$')
            {
                var tag = dollarTag.Match(text, index);

                if (tag.Success)
                {
                    var close = text.IndexOf(tag.Value, index + tag.Length, StringComparison.Ordinal);

                    if (close < 0)
                    {
                        throw new FormatException("Unterminated dollar quote at " + index);
                    }

                    index = close + tag.Length;
                    continue;
                }
            }

            if (c == '(')
            {
                depth++;
            }
            else if (c == ')')
            {
                depth--;

                if (depth == 0)
                {
                    values.Add(text.Substring(start, index - start).Trim());

                    return (values, index + 1);
                }
            }
            else if (c == ',' && depth == 1)
            {
                values.Add(text.Substring(start, index - start).Trim());
                start = index + 1;
            }

            index++;
        }

        throw new FormatException("Unterminated tuple at " + openParenthesis);
    }

    public static string? Text(string token)
    {
        if (string.Equals(token, "NULL", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (token.Length >= 2 && token[0] == '\'' && token[^1] == '\'')
        {
            return token[1..^1].Replace("''", "'", StringComparison.Ordinal);
        }

        var tag = dollarTag.Match(token);

        if (tag.Success && token.EndsWith(tag.Value, StringComparison.Ordinal) && token.Length >= 2 * tag.Length)
        {
            return token[tag.Length..^tag.Length];
        }

        return token;
    }

    public static int Int(string token)
    {
        return int.Parse(token, System.Globalization.CultureInfo.InvariantCulture);
    }

    public static int? NullableInt(string token)
    {
        return string.Equals(token, "NULL", StringComparison.OrdinalIgnoreCase) ? null : Int(token);
    }

    public static string Unquoted(string identifier)
    {
        return identifier.Trim().Trim('"');
    }

    private static int SkipQuoted(string text, int index)
    {
        var builder = new StringBuilder();
        index++;

        while (index < text.Length)
        {
            if (text[index] == '\'')
            {
                if (index + 1 < text.Length && text[index + 1] == '\'')
                {
                    builder.Append('\'');
                    index += 2;
                    continue;
                }

                return index + 1;
            }

            builder.Append(text[index]);
            index++;
        }

        throw new FormatException("Unterminated string literal");
    }
}
