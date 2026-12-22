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
using Jube.Data.Reporting;
using Jube.Schema.Fold.Models;
using Jube.Schema.Poco.Models;

namespace Jube.Schema.Poco
{
    public static class SchemaPocoJoin
    {
        private const string PartitionChildExplanation =
            "A partition of a partitioned table, which is mapped by its parent.";

        public static JoinedSchema Join(SchemaDescription description, ImmutableArray<PocoTable> pocos)
        {
            var pocoByTable = pocos.ToDictionary(p => p.TableName, StringComparer.Ordinal);
            var joined = new List<JoinedRelation>();
            var unexplained = new List<string>();

            foreach (var relation in description.Relations.Where(r => r.Schema == "public")
                         .OrderBy(r => r.Name, StringComparer.Ordinal))
            {
                pocoByTable.TryGetValue(relation.Name, out var poco);

                string? explanation = null;

                if (poco == null && relation.Kind == RelationKind.Partition)
                {
                    explanation = PartitionChildExplanation;
                }

                if (poco == null && explanation == null)
                {
                    unexplained.Add(relation.Name);
                }

                joined.Add(new JoinedRelation(relation, poco, explanation,
                    PostgresSqlValidator.IsDeniedRelation(relation.Name)));
            }

            var described = description.Relations.Where(r => r.Schema == "public").Select(r => r.Name)
                .ToHashSet(StringComparer.Ordinal);

            var columnsByTable = description.Relations.Where(r => r.Schema == "public")
                .ToDictionary(r => r.Name, r => r.Columns.Select(c => c.Name).ToHashSet(StringComparer.Ordinal),
                    StringComparer.Ordinal);

            var mapped = new List<MappedRelationship>();
            var broken = new List<string>();

            foreach (var poco in pocos.Where(p => described.Contains(p.TableName)))
            {
                foreach (var association in poco.Associations)
                {
                    if (association.TargetTable == null || !described.Contains(association.TargetTable))
                    {
                        broken.Add(
                            $"{poco.TableName}.{association.Property}: the target {association.TargetType} has no described table");

                        continue;
                    }

                    var missing = association.ThisKeys.Where(k => !columnsByTable[poco.TableName].Contains(k))
                        .Select(k => $"{poco.TableName}.{k}")
                        .Concat(association.OtherKeys.Where(k => !columnsByTable[association.TargetTable].Contains(k))
                            .Select(k => $"{association.TargetTable}.{k}")).ToList();

                    if (missing.Count > 0 || association.ThisKeys.Length == 0 ||
                        association.ThisKeys.Length != association.OtherKeys.Length)
                    {
                        broken.Add(
                            $"{poco.TableName}.{association.Property}: key columns {string.Join(", ", missing)} do not exist");

                        continue;
                    }

                    mapped.Add(new MappedRelationship(poco.TableName, association.Property, association.ThisKeys,
                        association.TargetTable, association.OtherKeys, association.Cardinality,
                        association.CanBeNull));
                }
            }

            return new JoinedSchema(description, [.. joined],
                [
                    .. mapped.OrderBy(m => m.FromTable, StringComparer.Ordinal)
                        .ThenBy(m => m.Property, StringComparer.Ordinal)
                ],
                [.. unexplained], [.. broken.OrderBy(b => b, StringComparer.Ordinal)]);
        }
    }
}