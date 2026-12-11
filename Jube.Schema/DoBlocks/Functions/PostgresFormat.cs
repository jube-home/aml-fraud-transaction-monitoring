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

using System.Text;
using Jube.Schema.DoBlocks.Exceptions;

namespace Jube.Schema.DoBlocks.Functions
{
    public static class PostgresFormat
    {
        public static string Format(string format, IReadOnlyList<object?> arguments)
        {
            var output = new StringBuilder();
            var position = 0;
            var next = 0;
            var numbered = false;
            var unnumbered = false;

            while (position < format.Length)
            {
                var character = format[position];

                if (character != '%')
                {
                    output.Append(character);
                    position++;

                    continue;
                }

                position++;

                if (position >= format.Length)
                {
                    throw new NotEvaluableException("format() ends inside a specifier");
                }

                if (format[position] == '%')
                {
                    output.Append('%');
                    position++;

                    continue;
                }

                var argumentNumber = ReadArgumentNumber(format, ref position);

                var leftAlign = false;

                while (position < format.Length && format[position] == '-')
                {
                    leftAlign = true;
                    position++;
                }

                var width = ReadNumber(format, ref position);

                if (position < format.Length && format[position] == '*')
                {
                    throw new NotEvaluableException("format() with a width taken from an argument is not supported");
                }

                if (position >= format.Length)
                {
                    throw new NotEvaluableException("format() ends inside a specifier");
                }

                var type = format[position];

                position++;

                int index;

                if (argumentNumber > 0)
                {
                    numbered = true;
                    index = argumentNumber - 1;
                }
                else
                {
                    unnumbered = true;
                    index = next;
                    next++;
                }

                if (numbered && unnumbered)
                {
                    throw new NotEvaluableException("format() mixes numbered and unnumbered specifiers");
                }

                if (index >= arguments.Count)
                {
                    throw new NotEvaluableException("too few arguments for format()");
                }

                var text = Convert(type, arguments[index]);

                if (width.HasValue && text.Length < width.Value)
                {
                    text = leftAlign ? text.PadRight(width.Value) : text.PadLeft(width.Value);
                }

                output.Append(text);
            }

            return output.ToString();
        }

        private static string Convert(char type, object? value)
        {
            switch (type)
            {
                case 's':
                    return value == null ? string.Empty : PostgresValues.ToText(value);
                case 'I':
                    return value == null
                        ? throw new NotEvaluableException("null values cannot be formatted as an SQL identifier")
                        : PostgresQuoting.QuoteIdentifier(PostgresValues.ToText(value));
                case 'L':
                    return value == null ? "NULL" : PostgresQuoting.QuoteLiteral(PostgresValues.ToText(value));
                default:
                    throw new NotEvaluableException("unrecognized format() type specifier " + type);
            }
        }

        private static int ReadArgumentNumber(string format, ref int position)
        {
            var cursor = position;

            while (cursor < format.Length && char.IsAsciiDigit(format[cursor]))
            {
                cursor++;
            }

            if (cursor <= position || cursor >= format.Length || format[cursor] != '$')
            {
                return 0;
            }

            var number = int.Parse(format.AsSpan(position, cursor - position),
                System.Globalization.CultureInfo.InvariantCulture);

            if (number < 1)
            {
                throw new NotEvaluableException("format specifies argument 0, but arguments are numbered from 1");
            }

            position = cursor + 1;

            return number;
        }

        private static int? ReadNumber(string format, ref int position)
        {
            var start = position;

            while (position < format.Length && char.IsAsciiDigit(format[position]))
            {
                position++;
            }

            return position > start
                ? int.Parse(format.AsSpan(start, position - start), System.Globalization.CultureInfo.InvariantCulture)
                : null;
        }
    }
}
