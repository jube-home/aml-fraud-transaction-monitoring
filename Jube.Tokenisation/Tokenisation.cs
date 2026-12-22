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

namespace Jube.Tokenisation
{
    using System.Text.RegularExpressions;

    public static partial class Tokenisation
    {
        public static List<string> ReturnTokens(string message)
        {
            var matches = TokenPattern().Matches(message);
            var returnList = new List<string>();

            foreach (var match in matches)
            {
                var key = match.ToString()?.Remove(0, 2);

                if (key == null)
                {
                    continue;
                }

                key = key.Remove(key.Length - 2, 2);
                returnList.Add(key);
            }

            return returnList;
        }

        [GeneratedRegex(@"\[@(.*?)\]")]
        private static partial Regex TokenPattern();
    }
}