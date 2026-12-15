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
using Jube.Schema.Diagrams.Models;
using Jube.Schema.Fold.Models;
using Jube.Schema.Relationships;
using Jube.Schema.Relationships.Models;

namespace Jube.Schema.Diagrams
{
    public static class ErdEntities
    {
        public static ErdEntity Bare(RelationshipGraph graph, string table)
        {
            var denied = graph.Denied.Contains(table);
            var different = !graph.Names.IsSameAsTable(table);

            if (!denied && !different)
            {
                return new ErdEntity(graph.Names.Id(table), null, []);
            }

            var alias = table;

            if (denied)
            {
                alias += $" ({JoinLines.DeniedPhrase})";
            }

            return new ErdEntity(graph.Names.Id(table), alias, []);
        }

        public static ErdEntity WithKeys(RelationshipGraph graph, string table, IEnumerable<SchemaRelationship> links,
            bool includePrimaryKey = true)
        {
            var relation = graph.Tables[table];
            var primary = RelationshipKeys.PrimaryKey(relation);

            var linked = links.ToList();
            var joined = linked.SelectMany(l => l.ChildTable == table ? l.ChildColumns : [])
                .Concat(linked.SelectMany(l => l.ParentTable == table ? l.ParentColumns : []))
                .ToHashSet(StringComparer.Ordinal);

            var foreign = graph.Relationships
                .Where(r => r.ChildTable == table && r.Origin == RelationshipOrigin.Declared)
                .SelectMany(r => r.ChildColumns).ToHashSet(StringComparer.Ordinal);

            var attributes = relation.Columns
                .Where(c => joined.Contains(c.Name) || (includePrimaryKey && primary.Contains(c.Name)))
                .Select(c => new ErdAttribute(MermaidTypes.Map(c.Type), MermaidIdentifiers.Attribute(c.Name),
                    string.Join(", ", Keys(relation, c, primary, foreign))))
                .ToImmutableArray();

            return Bare(graph, table) with { Attributes = attributes };
        }

        private static IEnumerable<string> Keys(RelationDescription relation, ColumnDescription column,
            ImmutableArray<string> primary, HashSet<string> foreign)
        {
            if (primary.Contains(column.Name))
            {
                yield return "PK";
            }

            if (foreign.Contains(column.Name))
            {
                yield return "FK";
            }

            if (!primary.Contains(column.Name) && RelationshipKeys.IsUnique(relation, [column.Name]))
            {
                yield return "UK";
            }
        }
    }
}