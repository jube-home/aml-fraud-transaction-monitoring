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
using Jube.Schema.Fold.Models;
using Jube.Schema.Poco.Models;
using Jube.Schema.Relationships.Models;

namespace Jube.Schema.Diagrams
{
    public sealed class RelationshipGraph
    {
        public RelationshipGraph(IEnumerable<RelationDescription> tables,
            ImmutableArray<SchemaRelationship> relationships,
            IEnumerable<string> denied)
        {
            Tables = tables.ToDictionary(t => t.Name, t => t, StringComparer.Ordinal);
            Relationships =
                [.. relationships.Where(r => Tables.ContainsKey(r.ChildTable) && Tables.ContainsKey(r.ParentTable))];
            Denied = denied.Where(Tables.ContainsKey).ToHashSet(StringComparer.Ordinal);
            Names = ErdNames.For(Tables.Keys);
        }

        public IReadOnlyDictionary<string, RelationDescription> Tables { get; }

        public ImmutableArray<SchemaRelationship> Relationships { get; }

        public IReadOnlySet<string> Denied { get; }

        public ErdNames Names { get; }

        public static RelationshipGraph From(IEnumerable<JoinedRelation> rendered,
            ImmutableArray<SchemaRelationship> relationships)
        {
            var list = rendered.ToList();

            return new RelationshipGraph(list.Select(r => r.Relation), relationships,
                list.Where(r => r.DeniedToDynamicSql).Select(r => r.Relation.Name));
        }

        public IEnumerable<SchemaRelationship> Touching(string table)
        {
            return Relationships.Where(r => r.ChildTable == table || r.ParentTable == table);
        }

        public static string Other(SchemaRelationship relationship, string table)
        {
            return relationship.ChildTable == table ? relationship.ParentTable : relationship.ChildTable;
        }
    }
}