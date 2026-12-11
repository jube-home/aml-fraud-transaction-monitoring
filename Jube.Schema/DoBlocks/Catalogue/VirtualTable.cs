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

namespace Jube.Schema.DoBlocks.Catalogue
{
    internal sealed class VirtualTable(string name, string[] columns, IReadOnlyList<object?[]> rows)
    {
        private readonly Dictionary<string, int> positions = columns
            .Select((c, i) => (c, i)).ToDictionary(p => p.c, p => p.i, StringComparer.Ordinal);

        public string Name { get; } = name;

        public string[] Columns { get; } = columns;

        public IReadOnlyList<object?[]> Rows { get; } = rows;

        public int Position(string column)
        {
            return positions.GetValueOrDefault(column, -1);
        }
    }
}
