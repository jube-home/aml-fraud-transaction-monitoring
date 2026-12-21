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

using System.Text.RegularExpressions;

namespace Jube.AskJooby.Validation
{
    public static partial class AttachmentClaims
    {
        [GeneratedRegex(@"`([^`/\\\r\n]+\.(?:csv|svg|png|jpg|xlsx|pdf))`", RegexOptions.IgnoreCase)]
        private static partial Regex NamedFilePattern();

        public static IReadOnlyList<string> UnattachedFiles(string reply, IEnumerable<string> attachedNames)
        {
            var attached = new HashSet<string>(attachedNames, StringComparer.OrdinalIgnoreCase);

            return
            [
                .. NamedFilePattern().Matches(reply)
                    .Select(match => match.Groups[1].Value.Trim())
                    .Where(name => !attached.Contains(name))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
            ];
        }

        public static string Note(IReadOnlyList<string> missing)
        {
            return "Jadek checked the attachments: nothing called " +
                   string.Join(", ", missing.Select(name => $"`{name}`")) +
                   " was attached to this conversation, so there is nothing to download. Ask again and check " +
                   "that the file appears under the reply.";
        }
    }
}
