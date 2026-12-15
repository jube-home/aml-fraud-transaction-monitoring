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

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.FirstResponder
{
    public sealed class FirstResponderThresholdSet
    {
        public static readonly FirstResponderThresholdSet Empty = new([]);

        private readonly Dictionary<string, FirstResponderThresholdOverride> overrides;

        public FirstResponderThresholdSet(IEnumerable<FirstResponderThresholdOverride> overrides)
        {
            this.overrides = overrides.Where(w => FirstResponderCatalogue.TryGet(w.Key, out _))
                .ToDictionary(k => k.Key, StringComparer.Ordinal);

            Hash = ComputeHash(this.overrides.Values);
        }

        public string? Hash { get; }

        public int Count => overrides.Count;

        public FirstResponderResolvedThreshold For(FirstResponderCheck check)
        {
            if (!overrides.TryGetValue(check.Key, out var applied))
            {
                return new FirstResponderResolvedThreshold(check.DefaultThreshold,
                    FirstResponderThresholdSource.Default,
                    true);
            }

            if (FirstResponderSourceChecks.IsFailedKey(check.Key) || applied.OverrideValue is null)
            {
                return new FirstResponderResolvedThreshold(check.DefaultThreshold,
                    FirstResponderThresholdSource.Default, applied.Active);
            }

            return new FirstResponderResolvedThreshold(applied.OverrideValue.Value,
                FirstResponderThresholdSource.Override, applied.Active);
        }

        private static string? ComputeHash(IEnumerable<FirstResponderThresholdOverride> applied)
        {
            var lines = applied.OrderBy(o => o.Key, StringComparer.Ordinal)
                .Select(s => string.Join('|', s.Key,
                    s.OverrideValue?.ToString("R", CultureInfo.InvariantCulture) ?? string.Empty,
                    s.Active ? "1" : "0"))
                .ToList();

            return lines.Count == 0
                ? null
                : Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))));
        }
    }
}