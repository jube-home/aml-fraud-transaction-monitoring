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
using Jube.Schema.Relationships.Models;

namespace Jube.Schema.Relationships
{
    public static class NameInference
    {
        private const string Suffix = "Id";
        private const string KeyColumn = "Id";

        public static (ImmutableArray<SchemaRelationship> Relationships, NameInferenceReport Report) Infer(
            IReadOnlyDictionary<string, RelationDescription> described,
            IReadOnlyCollection<SchemaRelationship> existing)
        {
            var used = existing.SelectMany(r => r.ChildColumns.Select(c => (r.ChildTable, Column: c)))
                .ToHashSet();

            var byFoldedName = described.Keys.GroupBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

            var inferred = new List<SchemaRelationship>();
            var unsuitable = 0;
            var collision = 0;
            var ownName = 0;
            var ownKey = 0;

            foreach (var child in described.Values.OrderBy(r => r.Name, StringComparer.Ordinal))
            {
                var childKey = RelationshipKeys.PrimaryKey(child);

                foreach (var column in child.Columns)
                {
                    if (column.Name.Length <= Suffix.Length ||
                        !column.Name.EndsWith(Suffix, StringComparison.Ordinal) ||
                        used.Contains((child.Name, column.Name)))
                    {
                        continue;
                    }

                    var target = column.Name[..^Suffix.Length];

                    if (!described.TryGetValue(target, out var parent))
                    {
                        continue;
                    }

                    if (byFoldedName[target] > 1)
                    {
                        collision++;

                        continue;
                    }

                    if (string.Equals(parent.Name, child.Name, StringComparison.Ordinal))
                    {
                        ownName++;

                        continue;
                    }

                    if (childKey.Length == 1 && childKey[0] == column.Name)
                    {
                        ownKey++;

                        continue;
                    }

                    var parentKey = RelationshipKeys.PrimaryKey(parent);
                    var parentKeyColumn = parentKey is [KeyColumn]
                        ? parent.Columns.FirstOrDefault(c => c.Name == KeyColumn)
                        : null;

                    if (parentKeyColumn == null || !RelationshipKeys.IsInteger(parentKeyColumn.Type) ||
                        !RelationshipKeys.IsInteger(column.Type))
                    {
                        unsuitable++;

                        continue;
                    }

                    ImmutableArray<string> childColumns = [column.Name];
                    ImmutableArray<string> parentColumns = [KeyColumn];
                    var unique = RelationshipKeys.IsUnique(child, childColumns);

                    inferred.Add(new SchemaRelationship(child.Name, childColumns, parent.Name, parentColumns,
                        RelationshipOrigin.ByName,
                        unique ? RelationshipCardinality.OneToOne : RelationshipCardinality.ManyToOne,
                        !column.NotNull));
                }
            }

            return ([.. inferred], new NameInferenceReport(inferred.Count, unsuitable, collision, ownName, ownKey));
        }
    }
}