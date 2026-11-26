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

using System;
using System.Text.RegularExpressions;

namespace Jube.Data.Helpers
{
    public static class LogCounterRegex
    {
        public static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(100);

        public static Regex Create(string pattern)
        {
            return Create(pattern, MatchTimeout);
        }

        public static Regex Create(string pattern, TimeSpan matchTimeout)
        {
            try
            {
                return new Regex(pattern, RegexOptions.NonBacktracking, matchTimeout);
            }
            catch (Exception ex) when (ex is NotSupportedException or ArgumentException)
            {
                return new Regex(pattern, RegexOptions.None, matchTimeout);
            }
        }

        public static bool IsLinearTime(Regex regex)
        {
            return (regex.Options & RegexOptions.NonBacktracking) != 0;
        }
    }
}
