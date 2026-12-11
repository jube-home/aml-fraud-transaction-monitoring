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

namespace Jube.Service.Repository.CaseFile
{
    public static class CaseFileName
    {
        public static string Clean(string? name)
        {
            var candidate = (name ?? string.Empty).Replace('\\', '/');
            candidate = candidate[(candidate.LastIndexOf('/') + 1)..];

            return new string(candidate
                .Where(c => !char.IsControl(c) && !IsInvisibleOrBidiControl(c) && c != '"' && c != '<' && c != '>' &&
                            c != '|' && c != ':' && c != '*' && c != '?')
                .ToArray()).Trim().TrimStart('.').TrimEnd('.', ' ');
        }

        private static bool IsInvisibleOrBidiControl(char c)
        {
            return c is '\u061C' or '\u200B' or '\u200E' or '\u200F' or '\u2028' or '\u2029' or '\u2060' or '\uFEFF'
                or >= '\u202A' and <= '\u202E' or >= '\u2066' and <= '\u2069';
        }
    }
}
