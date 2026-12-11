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

using System.Text;

namespace Jube.AskJooby.Reasoning
{
    public sealed class InlineThinkSplitter
    {
        private const string Open = "<think>";

        private const string Close = "</think>";

        private string pending = string.Empty;

        private bool inThink;

        private bool trimLeading;

        public bool Idle => !inThink && pending.Length == 0;

        public (string Content, string Reasoning) Feed(string delta)
        {
            var text = pending + delta;
            pending = string.Empty;

            var content = new StringBuilder();
            var reasoning = new StringBuilder();
            var at = 0;

            while (at < text.Length)
            {
                var tag = inThink ? Close : Open;
                var target = inThink ? reasoning : content;
                var found = text.IndexOf(tag, at, StringComparison.OrdinalIgnoreCase);

                if (found >= 0)
                {
                    Append(target, text.AsSpan(at, found - at));
                    at = found + tag.Length;

                    if (inThink)
                    {
                        trimLeading = true;
                    }

                    inThink = !inThink;

                    continue;
                }

                var keep = PartialTagLength(text, at, tag);
                Append(target, text.AsSpan(at, text.Length - at - keep));
                pending = text.Substring(text.Length - keep, keep);

                break;
            }

            return (content.ToString(), reasoning.ToString());
        }

        public (string Content, string Reasoning) Finish()
        {
            var rest = pending;
            pending = string.Empty;

            if (rest.Length == 0)
            {
                return (string.Empty, string.Empty);
            }

            return inThink ? (string.Empty, rest) : (rest, string.Empty);
        }

        private void Append(StringBuilder target, ReadOnlySpan<char> value)
        {
            if (value.Length == 0)
            {
                return;
            }

            if (trimLeading && !inThink)
            {
                value = value.TrimStart();

                if (value.Length == 0)
                {
                    return;
                }
            }

            if (!inThink)
            {
                trimLeading = false;
            }

            target.Append(value);
        }

        private static int PartialTagLength(string text, int from, string tag)
        {
            var longest = Math.Min(tag.Length - 1, text.Length - from);

            for (var length = longest; length > 0; length--)
            {
                if (string.Compare(text, text.Length - length, tag, 0, length,
                        StringComparison.OrdinalIgnoreCase) == 0)
                {
                    return length;
                }
            }

            return 0;
        }
    }
}
