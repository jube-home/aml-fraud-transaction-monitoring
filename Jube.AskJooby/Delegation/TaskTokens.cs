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

namespace Jube.AskJooby.Delegation
{
    public static class TaskTokens
    {
        public static IReadOnlySet<string> Of(string? task)
        {
            var tokens = new HashSet<string>(StringComparer.Ordinal);

            if (string.IsNullOrWhiteSpace(task))
            {
                return tokens;
            }

            var word = new System.Text.StringBuilder();

            foreach (var character in task.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(character))
                {
                    word.Append(character);

                    continue;
                }

                Flush(word, tokens);
            }

            Flush(word, tokens);

            return tokens;
        }

        public static double Overlap(IReadOnlySet<string> left, IReadOnlySet<string> right)
        {
            if (left.Count == 0 || right.Count == 0)
            {
                return 0;
            }

            var shared = left.Count(right.Contains);
            var union = left.Count + right.Count - shared;

            return (double)shared / union;
        }

        private static void Flush(System.Text.StringBuilder word, HashSet<string> tokens)
        {
            if (word.Length > 1)
            {
                tokens.Add(word.ToString());
            }

            word.Clear();
        }
    }
}
