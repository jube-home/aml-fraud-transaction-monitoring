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
    public static class LocalReturnUrl
    {
        public static string Sanitise(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "/";
            }

            if (!value.StartsWith('/'))
            {
                return "/";
            }

            var candidate = value;
            var settled = false;

            for (var pass = 0; pass < 4 && !settled; pass++)
            {
                if (candidate.StartsWith("//", StringComparison.Ordinal)
                    || candidate.Any(c => char.IsControl(c) || c == '\\'))
                {
                    return "/";
                }

                var decoded = Uri.UnescapeDataString(candidate);

                settled = string.Equals(decoded, candidate, StringComparison.Ordinal);
                candidate = decoded;
            }

            if (!settled || !Uri.TryCreate(value, UriKind.Relative, out _))
            {
                return "/";
            }

            return value;
        }
    }
}
