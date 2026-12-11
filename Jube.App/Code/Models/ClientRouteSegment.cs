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

namespace Jube.App.Code.Models
{
    public sealed class ClientRouteSegment
    {
        private static readonly TimeSpan matchTimeout = TimeSpan.FromMilliseconds(100);

        private readonly string? literal;
        private readonly Regex? parameter;

        private ClientRouteSegment(string? literal, Regex? parameter)
        {
            this.literal = literal;
            this.parameter = parameter;
        }

        public static ClientRouteSegment Literal(string text)
        {
            return new ClientRouteSegment(text, null);
        }

        public static ClientRouteSegment Parameter(string? pattern)
        {
            return new ClientRouteSegment(null, pattern == null
                ? null
                : new Regex($"^(?:{pattern})$",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeout));
        }

        public bool Matches(string segment)
        {
            if (segment.Length == 0)
            {
                return false;
            }

            if (literal != null)
            {
                return segment.Equals(literal, StringComparison.OrdinalIgnoreCase);
            }

            return parameter == null || parameter.IsMatch(segment);
        }
    }
}
