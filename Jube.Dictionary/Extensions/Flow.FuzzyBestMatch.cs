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

namespace Jube.Dictionary.Extensions
{
    public static partial class Extensions
    {
        [Description(
            "Replaces the value being tested with the original text of the best fuzzy match in the List token, or null.")]
        public static Flow<string?> FuzzyBestMatch(this Flow<string?> flow,
            [Description("The List token whose entries are compared.")]
            IEnumerable<string>? list,
            [Description("The fuzzy options string, for example jw 0.9 nocase; null for the default profile.")]
            string? options)
        {
            if (flow.IsDecided)
            {
                return flow.Carry((string?)null);
            }

            return flow.Carry(flow.Value.FuzzyBestMatch(list, options));
        }
    }
}