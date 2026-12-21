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

using System.Linq;
using Jube.Schema.Diagrams;
using Jube.Schema.Poco.Models;
using Jube.Schema.Relationships;
using Jube.Schema.Rendering;
using Jube.Test.Schema.Fold;

namespace Jube.Test.Schema.Diagrams
{
    public static class ErdHarness
    {
        public static JoinedSchema Joined(string[] statements, MappedRelationship[]? mapped = null,
            string[]? denied = null)
        {
            var description = FoldSql.Fold(statements);

            var relations = description.Relations.Where(r => r.Schema == "public")
                .Select(r => new JoinedRelation(r, null, null, denied?.Contains(r.Name) == true));

            return new JoinedSchema(description, [.. relations], [.. mapped ?? []], [], []);
        }

        public static RelationshipGraph Graph(JoinedSchema joined)
        {
            return RelationshipGraph.From(joined.Relations.Where(SchemaPageBuilder.IsRendered),
                RelationshipCatalogue.Build(joined));
        }

        public static MappedRelationship Mapped(string from, string[] fromColumns, string to, string[] toColumns,
            AssociationCardinality cardinality = AssociationCardinality.ToOne)
        {
            return new MappedRelationship(from, "Property", [.. fromColumns], to, [.. toColumns], cardinality, false);
        }
    }
}