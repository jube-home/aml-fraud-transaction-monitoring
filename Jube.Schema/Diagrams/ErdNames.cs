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

namespace Jube.Schema.Diagrams
{
    public sealed class ErdNames
    {
        private readonly Dictionary<string, string> identifiers;

        private ErdNames(Dictionary<string, string> identifiers)
        {
            this.identifiers = identifiers;
        }

        public static ErdNames For(IEnumerable<string> tables)
        {
            var names = tables.Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal).ToList();
            var assigned = new Dictionary<string, string>(StringComparer.Ordinal);
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var name in names)
            {
                if (MermaidIdentifiers.Entity(name) == name && taken.Add(name))
                {
                    assigned[name] = name;
                }
            }

            foreach (var name in names.Where(n => !assigned.ContainsKey(n)))
            {
                var basis = MermaidIdentifiers.Entity(name);
                var candidate = basis;
                var number = 2;

                while (!taken.Add(candidate))
                {
                    var suffix = "_" + number++.ToString(System.Globalization.CultureInfo.InvariantCulture);

                    candidate = (basis.Length + suffix.Length > MermaidIdentifiers.MaximumLength
                        ? basis[..(MermaidIdentifiers.MaximumLength - suffix.Length)]
                        : basis) + suffix;
                }

                assigned[name] = candidate;
            }

            return new ErdNames(assigned);
        }

        public string Id(string table)
        {
            return identifiers[table];
        }

        public bool Contains(string table)
        {
            return identifiers.ContainsKey(table);
        }

        public bool IsSameAsTable(string table)
        {
            return identifiers[table] == table;
        }
    }
}
