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

namespace Jube.Schema.Relationships
{
    public static class RelationshipCatalogue
    {
        public static ImmutableArray<SchemaRelationship> Build(JoinedSchema joined)
        {
            return Analyse(joined).Relationships;
        }

        public static RelationshipAnalysis Analyse(JoinedSchema joined)
        {
            var described = joined.Relations.Where(r => r.Relation.Kind != RelationKind.Partition)
                .ToDictionary(r => r.Relation.Name, r => r.Relation, StringComparer.Ordinal);

            var strongest = new Dictionary<string, SchemaRelationship>(StringComparer.Ordinal);

            foreach (var relation in described.Values.OrderBy(r => r.Name, StringComparer.Ordinal))
            {
                foreach (var key in relation.Constraints.Where(c => c.Kind == ConstraintKind.ForeignKey))
                {
                    if (key.ReferencedTable == null || key.ReferencedSchema != "public" ||
                        !described.TryGetValue(key.ReferencedTable, out var parent))
                    {
                        continue;
                    }

                    var parentColumns = key.ReferencedColumns.Length > 0
                        ? key.ReferencedColumns
                        : RelationshipKeys.PrimaryKey(parent);

                    if (parentColumns.Length != key.Columns.Length)
                    {
                        continue;
                    }

                    Add(strongest, new SchemaRelationship(relation.Name, key.Columns, parent.Name, parentColumns,
                        RelationshipOrigin.Declared,
                        RelationshipKeys.IsUnique(relation, key.Columns)
                            ? RelationshipCardinality.OneToOne
                            : RelationshipCardinality.ManyToOne,
                        RelationshipKeys.AnyNullable(relation, key.Columns)));
                }
            }

            var declared = strongest.Values.Select(r => r.Key).ToHashSet(StringComparer.Ordinal);

            foreach (var mapped in joined.MappedRelationships)
            {
                var forward = new SchemaRelationship(mapped.FromTable, mapped.FromColumns, mapped.ToTable,
                    mapped.ToColumns,
                    RelationshipOrigin.MappedInCode);

                var reverse = new SchemaRelationship(mapped.ToTable, mapped.ToColumns, mapped.FromTable,
                    mapped.FromColumns,
                    RelationshipOrigin.MappedInCode);

                if (declared.Contains(forward.Key) || declared.Contains(reverse.Key))
                {
                    continue;
                }

                var fromUnique = described.TryGetValue(mapped.FromTable, out var from) &&
                                 RelationshipKeys.IsUnique(from, mapped.FromColumns);

                var toUnique = described.TryGetValue(mapped.ToTable, out var to) &&
                               RelationshipKeys.IsUnique(to, mapped.ToColumns);

                if (toUnique != fromUnique)
                {
                    var child = toUnique ? from : to;
                    var oriented = toUnique ? forward : reverse;

                    Add(strongest, oriented with
                    {
                        ParentOptional = child != null && RelationshipKeys.AnyNullable(child, oriented.ChildColumns)
                    });

                    continue;
                }

                var canonical = string.CompareOrdinal(forward.Key, reverse.Key) <= 0 ? forward : reverse;

                Add(strongest, canonical with
                {
                    Cardinality = fromUnique ? RelationshipCardinality.OneToOne : RelationshipCardinality.Unspecified,
                    DirectionKnown = false
                });
            }

            var inference = NameInference.Infer(described, [.. strongest.Values]);

            foreach (var relationship in inference.Relationships)
            {
                Add(strongest, relationship);
            }

            return new RelationshipAnalysis(
                [
                    .. strongest.Values.OrderBy(r => r.ChildTable, StringComparer.Ordinal)
                        .ThenBy(r => r.ParentTable, StringComparer.Ordinal)
                        .ThenBy(r => string.Join(",", r.ChildColumns), StringComparer.Ordinal)
                        .ThenBy(r => r.Origin)
                ],
                inference.Report);
        }

        private static void Add(Dictionary<string, SchemaRelationship> strongest, SchemaRelationship relationship)
        {
            if (!strongest.TryGetValue(relationship.Key, out var existing) || relationship.Origin < existing.Origin)
            {
                strongest[relationship.Key] = relationship;
            }
        }
    }
}