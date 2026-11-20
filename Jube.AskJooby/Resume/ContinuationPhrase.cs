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

namespace Jube.AskJooby.Resume
{
    public static class ContinuationPhrase
    {
        private const int MaxCharacters = 60;

        private static readonly HashSet<string> phrases = new(StringComparer.Ordinal)
        {
            "continue",
            "carry on",
            "go on",
            "keep going",
            "resume",
            "proceed",
            "pick it up",
            "pick this up",
            "pick that up",
            "continue from there",
            "continue from where you left off",
            "continue from where you stopped",
            "continue where you left off",
            "continue where you stopped",
            "carry on from there",
            "carry on where you left off",
            "pick up where you left off",
            "pick up where you stopped"
        };

        public static bool IsContinuation(string? text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length > MaxCharacters)
            {
                return false;
            }

            var normalised = Normalise(text);

            foreach (var prefix in new[] { "please ", "ok ", "okay ", "yes " })
            {
                if (normalised.StartsWith(prefix, StringComparison.Ordinal))
                {
                    normalised = normalised[prefix.Length..];
                }
            }

            foreach (var suffix in new[] { " please", " thanks", " thank you" })
            {
                if (normalised.EndsWith(suffix, StringComparison.Ordinal))
                {
                    normalised = normalised[..^suffix.Length];
                }
            }

            return phrases.Contains(normalised);
        }

        private static string Normalise(string text)
        {
            var builder = new StringBuilder(text.Length);

            foreach (var character in text.ToLowerInvariant())
            {
                builder.Append(char.IsLetter(character) ? character : ' ');
            }

            return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
