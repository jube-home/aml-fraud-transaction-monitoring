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
using System.Collections.Generic;
using System.Linq;
using Jube.Svirfd.Models;
using Svirfd;

namespace Jube.Svirfd
{
    public static class SvirfdDrift
    {
        private const double ScoreTolerance = 0.05;
        private const string AddressTypePrefix = $"{nameof(IpResponse.AddressType)}.";

        private static readonly HashSet<string> ignored = new(StringComparer.Ordinal)
        {
            $"{AddressTypePrefix}Model",
            $"{AddressTypePrefix}Evidence.Count"
        };

        private static readonly HashSet<string> scores = new(StringComparer.Ordinal)
        {
            $"{AddressTypePrefix}Residential",
            $"{AddressTypePrefix}Mobile",
            $"{AddressTypePrefix}Hosting",
            $"{AddressTypePrefix}Business"
        };

        public static IReadOnlyList<SvirfdDriftItem> Compare(IpResponse? stored, IpResponse? fresh)
        {
            var items = new List<SvirfdDriftItem>();

            if (stored == null || fresh == null)
            {
                return items;
            }

            items.AddRange(from member in SvirfdMembers.Scalars
                where !member.Volatile && Compared(member.Name, stored)
                let before = member.Read(stored)
                let after = member.Read(fresh)
                where !Same(member.Name, before, after)
                select new SvirfdDriftItem(member.Name, SvirfdMembers.ToText(before), SvirfdMembers.ToText(after)));

            return items;
        }

        private static bool Compared(string name, IpResponse stored)
        {
            return !ignored.Contains(name) &&
                   (stored.AddressType != null || !name.StartsWith(AddressTypePrefix, StringComparison.Ordinal));
        }

        private static bool Same(string name, object? before, object? after)
        {
            if (before == null && after == null)
            {
                return true;
            }

            if (before == null || after == null)
            {
                return false;
            }

            return (before, after) switch
            {
                (double a, double b) when scores.Contains(name) => Math.Abs(a - b) < ScoreTolerance,
                (double a, double b) => Math.Abs(a - b) < 0.000001,
                (string left, string right) => string.Equals(left, right, StringComparison.Ordinal),
                _ => Equals(before, after)
            };
        }
    }
}