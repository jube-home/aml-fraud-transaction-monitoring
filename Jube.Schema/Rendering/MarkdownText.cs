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
using Jube.Schema.Rendering.Exceptions;

namespace Jube.Schema.Rendering
{
    public static class MarkdownText
    {
        private const string RawOpen = "{% raw %}";
        private const string RawClose = "{% endraw %}";

        public static string Escape(string text)
        {
            var builder = new StringBuilder(text.Length + 8);
            var lineStart = true;

            foreach (var character in text.Replace("\r\n", "\n", StringComparison.Ordinal))
            {
                if (character == '\n')
                {
                    builder.Append('\n');
                    lineStart = true;

                    continue;
                }

                if (character is '\\' or '`' or '*' or '_' or '[' or ']' or '<' or '>' or '|' or '&' ||
                    (lineStart && character is '#' or '+' or '-' or '=' or '~'))
                {
                    builder.Append('\\');
                }

                builder.Append(character);
                lineStart = false;
            }

            return builder.ToString();
        }

        public static string Fence(string language, string content)
        {
            var longest = 0;
            var run = 0;

            foreach (var character in content)
            {
                run = character == '`' ? run + 1 : 0;
                longest = Math.Max(longest, run);
            }

            var fence = new string('`', Math.Max(3, longest + 1));

            return $"{fence}{language}\n{content}\n{fence}";
        }

        public static string ProtectFromLiquid(string body)
        {
            if (body.Contains(RawClose, StringComparison.Ordinal))
            {
                throw new UnrenderableSchemaException(
                    "A description contains the text that closes a Liquid raw block, which cannot be protected.");
            }

            if (!body.Contains("{{", StringComparison.Ordinal) && !body.Contains("{%", StringComparison.Ordinal) &&
                !body.Contains("{#", StringComparison.Ordinal))
            {
                return body;
            }

            return $"{RawOpen}\n{body.TrimEnd('\n')}\n{RawClose}\n";
        }

        public static string RemoveLiquidProtection(string body)
        {
            var trimmed = body.TrimStart('\n');

            if (!trimmed.StartsWith(RawOpen + "\n", StringComparison.Ordinal))
            {
                return body;
            }

            var inner = trimmed[(RawOpen.Length + 1)..];
            var end = inner.LastIndexOf("\n" + RawClose, StringComparison.Ordinal);

            return end < 0 ? body : inner[..end] + "\n";
        }

        public static string Plural(int count, string singular)
        {
            return $"{count} {singular}{(count == 1 ? string.Empty : "s")}";
        }

        public static string FirstSentence(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            var flat = string.Join(" ", text.Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim()));

            var stop = flat.IndexOf(". ", StringComparison.Ordinal);

            return stop < 0 ? flat : flat[..(stop + 1)];
        }
    }
}
