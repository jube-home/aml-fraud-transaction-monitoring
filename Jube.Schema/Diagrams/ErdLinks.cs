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
using Jube.Schema.Relationships.Models;

namespace Jube.Schema.Diagrams
{
    public static class ErdLinks
    {
        public static ErdLink Create(SchemaRelationship relationship, RelationshipGraph graph, bool columns = true)
        {
            string left;
            string right;
            string line;

            if (!relationship.DirectionKnown)
            {
                (left, right) = relationship.Cardinality == RelationshipCardinality.OneToOne
                    ? ("|o", "o|")
                    : ("}o", "o{");

                line = "..";
            }
            else
            {
                left = relationship.Cardinality == RelationshipCardinality.OneToOne ? "|o" : "}o";
                right = relationship.ParentOptional ? "o|" : "||";
                line = relationship.Origin == RelationshipOrigin.Declared ? "--" : "..";
            }

            return new ErdLink(graph.Names.Id(relationship.ChildTable), left, line, right,
                graph.Names.Id(relationship.ParentTable), JoinLines.DiagramLabel(relationship, graph.Denied, columns));
        }

        public static IEnumerable<ErdLink> Create(IEnumerable<SchemaRelationship> relationships,
            RelationshipGraph graph,
            bool columns = true)
        {
            return relationships
                .OrderBy(r => graph.Names.Id(r.ChildTable), StringComparer.Ordinal)
                .ThenBy(r => graph.Names.Id(r.ParentTable), StringComparer.Ordinal)
                .ThenBy(r => string.Join(",", r.ChildColumns), StringComparer.Ordinal)
                .ThenBy(r => string.Join(",", r.ParentColumns), StringComparer.Ordinal)
                .Select(r => Create(r, graph, columns));
        }
    }
}