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

namespace Jube.AskJooby.Planning
{
    public static class ChildAsk
    {
        public const string Heading = "The caller's original request, verbatim";

        public static string Wrap(string? ask, string slice, int maxAskCharacters)
        {
            if (string.IsNullOrWhiteSpace(ask))
            {
                return slice;
            }

            var quoted = ask.Length > maxAskCharacters ? ask[..maxAskCharacters].TrimEnd() + "..." : ask;

            return $"{Heading} (cut at {maxAskCharacters} characters):\n{quoted}\n\n"
                   + $"Your slice of it is:\n{slice}\n\n"
                   + "Report: what you found, the evidence, and what you could not establish.";
        }
    }
}
