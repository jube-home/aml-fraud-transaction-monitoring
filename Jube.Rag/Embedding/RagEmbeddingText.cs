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

namespace Jube.Rag.Embedding
{
    internal static class RagEmbeddingText
    {
        public static string Truncate(string text, int maxChars)
        {
            if (text.Length <= maxChars)
            {
                return text;
            }

            var cut = maxChars;

            if (cut > 0 && char.IsHighSurrogate(text[cut - 1]))
            {
                cut--;
            }

            return text[..cut];
        }

        public static string Sanitise(string text)
        {
            StringBuilder? builder = null;

            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                var valid = true;

                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        builder?.Append(c).Append(text[i + 1]);
                        i++;
                        continue;
                    }

                    valid = false;
                }
                else if (char.IsLowSurrogate(c))
                {
                    valid = false;
                }

                if (valid)
                {
                    builder?.Append(c);
                    continue;
                }

                builder ??= new StringBuilder(text.Length).Append(text, 0, i);
                builder.Append('\uFFFD');
            }

            return builder?.ToString() ?? text;
        }

        public static bool IsUsableVector(IReadOnlyList<float>? vector, int dimensions)
        {
            if (vector is null || vector.Count != dimensions)
            {
                return false;
            }

            return vector.All(float.IsFinite);
        }
    }
}
