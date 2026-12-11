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
using System.Linq;

namespace Jube.App.Code
{
    public static class ClientShellPath
    {
        private const int DecodePasses = 4;

        private static readonly char[] segmentSeparators = ['/', '\\'];

        public static bool NamesApi(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            var candidate = path;

            for (var pass = 0; pass < DecodePasses; pass++)
            {
                if (candidate.Split(segmentSeparators).Any(IsApiSegment))
                {
                    return true;
                }

                var decoded = Uri.UnescapeDataString(candidate);

                if (string.Equals(decoded, candidate, StringComparison.Ordinal))
                {
                    return false;
                }

                candidate = decoded;
            }

            return true;
        }

        private static bool IsApiSegment(string segment)
        {
            var parameterStart = segment.IndexOf(';');
            var name = parameterStart < 0 ? segment : segment[..parameterStart];

            return name.Trim().Trim('.').Trim().Equals("api", StringComparison.OrdinalIgnoreCase);
        }
    }
}
