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

using System.Collections.Immutable;
using Jube.Schema.Lookup.Models;
using Jube.Schema.Poco.Models;

namespace Jube.Schema.Lookup
{
    public static class SchemaNameMatcher
    {
        public const int MaximumSuggestions = 5;

        public static SchemaTableMatch Match(string? asked, IReadOnlyDictionary<string, JoinedRelation> tables)
        {
            var name = asked?.Trim() ?? string.Empty;

            if (name is ['"', .., '"'])
            {
                name = name[1..^1].Replace("\"\"", "\"", StringComparison.Ordinal);
            }

            if (tables.TryGetValue(name, out var exact))
            {
                return new SchemaTableMatch(name, exact, false, false, []);
            }

            var sameIgnoringCase = tables.Keys
                .Where(t => string.Equals(t, name, StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.Ordinal)
                .ToImmutableArray();

            return sameIgnoringCase.Length switch
            {
                1 => new SchemaTableMatch(name, tables[sameIgnoringCase[0]], true, false, []),
                > 1 => new SchemaTableMatch(name, null, false, true, sameIgnoringCase),
                _ => new SchemaTableMatch(name, null, false, false, Suggest(name, tables.Keys))
            };
        }

        public static ImmutableArray<string> Suggest(string name, IEnumerable<string> candidates)
        {
            if (name.Length == 0)
            {
                return [];
            }

            var threshold = Math.Max(2, name.Length / 3);

            return
            [
                .. candidates
                    .Select(candidate => (Candidate: candidate, Rank: Rank(name, candidate, threshold)))
                    .Where(c => c.Rank.HasValue)
                    .OrderBy(c => c.Rank!.Value)
                    .ThenBy(c => c.Candidate.Length)
                    .ThenBy(c => c.Candidate, StringComparer.Ordinal)
                    .Take(MaximumSuggestions)
                    .Select(c => c.Candidate)
            ];
        }

        public static int Distance(string a, string b)
        {
            var previous = new int[b.Length + 1];
            var current = new int[b.Length + 1];

            for (var j = 0; j <= b.Length; j++)
            {
                previous[j] = j;
            }

            for (var i = 1; i <= a.Length; i++)
            {
                current[0] = i;

                for (var j = 1; j <= b.Length; j++)
                {
                    var substitution = previous[j - 1] +
                                       (char.ToUpperInvariant(a[i - 1]) == char.ToUpperInvariant(b[j - 1]) ? 0 : 1);

                    current[j] = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), substitution);
                }

                (previous, current) = (current, previous);
            }

            return previous[b.Length];
        }

        private static int? Rank(string name, string candidate, int threshold)
        {
            if (candidate.Contains(name, StringComparison.OrdinalIgnoreCase))
            {
                return candidate.Length - name.Length;
            }

            if (name.Contains(candidate, StringComparison.OrdinalIgnoreCase) && candidate.Length >= 4)
            {
                return 1000 + name.Length - candidate.Length;
            }

            var distance = Distance(name, candidate);

            return distance <= threshold ? 2000 + distance : null;
        }
    }
}
