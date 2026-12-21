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

using Jube.Schema.Diagrams.Models;

namespace Jube.Schema.Diagrams
{
    public static class TableNeighbourhoods
    {
        public const int Cap = 8;

        public static TableNeighbourhood For(string table, RelationshipGraph graph, int cap = Cap)
        {
            var touching = graph.Touching(table).ToList();

            var neighbours = touching.Where(r => r.ChildTable != r.ParentTable)
                .GroupBy(r => RelationshipGraph.Other(r, table), StringComparer.Ordinal)
                .Select(g => (Table: g.Key, Strongest: g.Min(r => r.Origin)))
                .OrderBy(n => n.Strongest).ThenBy(n => n.Table, StringComparer.Ordinal)
                .ToList();

            var drawn = neighbours.Take(cap).Select(n => n.Table).ToHashSet(StringComparer.Ordinal);

            return new TableNeighbourhood(table, [.. drawn.OrderBy(n => n, StringComparer.Ordinal)], neighbours.Count,
            [
                .. touching.Where(r =>
                    r.ChildTable == r.ParentTable || drawn.Contains(RelationshipGraph.Other(r, table)))
            ]);
        }
    }
}