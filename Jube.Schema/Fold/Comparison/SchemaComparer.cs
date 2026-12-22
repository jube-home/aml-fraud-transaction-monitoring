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

using Jube.Schema.Fold.Comparison.Models;
using Jube.Schema.Fold.Models;
using Jube.Schema.Fold.Normalisation;

namespace Jube.Schema.Fold.Comparison
{
    public static class SchemaComparer
    {
        public static IReadOnlyList<SchemaDifference> Compare(SchemaDescription expected, SchemaDescription actual)
        {
            var differences = new List<SchemaDifference>();

            Sets(differences, DifferenceFacet.Schema, string.Empty, expected.Schemas, actual.Schemas);
            Sets(differences, DifferenceFacet.Extension, string.Empty, expected.Extensions, actual.Extensions);

            var left = expected.Relations.ToDictionary(r => (r.Schema, r.Name));
            var right = actual.Relations.ToDictionary(r => (r.Schema, r.Name));

            foreach (var key in left.Keys.Union(right.Keys).OrderBy(k => k.Schema, StringComparer.Ordinal)
                         .ThenBy(k => k.Name, StringComparer.Ordinal))
            {
                var name = $"{key.Schema}.{key.Name}";
                var hasLeft = left.TryGetValue(key, out var l);
                var hasRight = right.TryGetValue(key, out var r);

                if (!hasLeft || !hasRight)
                {
                    differences.Add(new SchemaDifference(DifferenceFacet.Relation, name, string.Empty,
                        hasLeft ? l!.Kind.ToString() : SchemaDifference.Absent,
                        hasRight ? r!.Kind.ToString() : SchemaDifference.Absent));

                    continue;
                }

                CompareRelation(differences, name, l!, r!);
            }

            return differences;
        }

        private static void CompareRelation(List<SchemaDifference> differences, string name,
            RelationDescription expected, RelationDescription actual)
        {
            if (expected.Kind != actual.Kind)
            {
                differences.Add(new SchemaDifference(DifferenceFacet.RelationKind, name, string.Empty,
                    expected.Kind.ToString(), actual.Kind.ToString()));
            }

            Text(differences, DifferenceFacet.RelationComment, name, string.Empty, expected.Comment, actual.Comment);

            if (expected.Kind == RelationKind.Partition || actual.Kind == RelationKind.Partition)
            {
                Text(differences, DifferenceFacet.PartitionParent, name, string.Empty,
                    expected.PartitionOf == null ? null : $"{expected.PartitionOfSchema}.{expected.PartitionOf}",
                    actual.PartitionOf == null ? null : $"{actual.PartitionOfSchema}.{actual.PartitionOf}");

                Text(differences, DifferenceFacet.PartitionBound, name, string.Empty,
                    expected.PartitionBound == null ? null : ExpressionNormaliser.Squash(expected.PartitionBound),
                    actual.PartitionBound == null ? null : ExpressionNormaliser.Squash(actual.PartitionBound));

                return;
            }

            Text(differences, DifferenceFacet.PartitionKey, name, string.Empty,
                expected.PartitionKey == null ? null : ExpressionNormaliser.Squash(expected.PartitionKey),
                actual.PartitionKey == null ? null : ExpressionNormaliser.Squash(actual.PartitionKey));

            Text(differences, DifferenceFacet.StorageOptions, name, string.Empty,
                string.Join(",", expected.StorageOptions.Order(StringComparer.Ordinal)),
                string.Join(",", actual.StorageOptions.Order(StringComparer.Ordinal)));

            Columns(differences, name, expected, actual);
            Constraints(differences, name, expected, actual);
            Indexes(differences, name, expected, actual);
        }

        private static void Columns(List<SchemaDifference> differences, string name, RelationDescription expected,
            RelationDescription actual)
        {
            var left = expected.Columns.ToDictionary(c => c.Name);
            var right = actual.Columns.ToDictionary(c => c.Name);

            foreach (var column in left.Keys.Union(right.Keys).Order(StringComparer.Ordinal))
            {
                if (!left.TryGetValue(column, out var l) || !right.TryGetValue(column, out var r))
                {
                    differences.Add(new SchemaDifference(DifferenceFacet.Column, name, column,
                        left.TryGetValue(column, out var onLeft) ? onLeft.Type : SchemaDifference.Absent,
                        right.TryGetValue(column, out var onRight) ? onRight.Type : SchemaDifference.Absent));

                    continue;
                }

                Text(differences, DifferenceFacet.ColumnType, name, column, l.Type, r.Type);

                Text(differences, DifferenceFacet.ColumnNullability, name, column, l.NotNull ? "not null" : "null",
                    r.NotNull ? "not null" : "null");

                Text(differences, DifferenceFacet.ColumnDefault, name, column,
                    l.Default == null ? null : ExpressionNormaliser.Normalise(l.Default),
                    r.Default == null ? null : ExpressionNormaliser.Normalise(r.Default));

                Text(differences, DifferenceFacet.ColumnIdentity, name, column, l.Identity.ToString(),
                    r.Identity.ToString());

                Text(differences, DifferenceFacet.ColumnGenerated, name, column,
                    l.GeneratedExpression == null ? null : ExpressionNormaliser.Normalise(l.GeneratedExpression),
                    r.GeneratedExpression == null ? null : ExpressionNormaliser.Normalise(r.GeneratedExpression));

                Text(differences, DifferenceFacet.ColumnComment, name, column, l.Comment, r.Comment);
            }

            var common = expected.Columns.Select(c => c.Name).Where(right.ContainsKey).ToList();
            var commonRight = actual.Columns.Select(c => c.Name).Where(left.ContainsKey).ToList();

            if (!common.SequenceEqual(commonRight))
            {
                differences.Add(new SchemaDifference(DifferenceFacet.ColumnOrder, name, string.Empty,
                    string.Join(",", common), string.Join(",", commonRight)));
            }
        }

        private static void Constraints(List<SchemaDifference> differences, string name,
            RelationDescription expected, RelationDescription actual)
        {
            var left = expected.Constraints.ToDictionary(c => c.Name);
            var right = actual.Constraints.ToDictionary(c => c.Name);

            foreach (var constraint in left.Keys.Union(right.Keys).Order(StringComparer.Ordinal))
            {
                if (!left.TryGetValue(constraint, out var l) || !right.TryGetValue(constraint, out var r))
                {
                    differences.Add(new SchemaDifference(DifferenceFacet.Constraint, name, constraint,
                        left.TryGetValue(constraint, out var onLeft) ? Describe(onLeft) : SchemaDifference.Absent,
                        right.TryGetValue(constraint, out var onRight) ? Describe(onRight) : SchemaDifference.Absent));

                    continue;
                }

                Text(differences, DifferenceFacet.ConstraintDefinition, name, constraint, Describe(l), Describe(r));
            }
        }

        private static string Describe(ConstraintDescription constraint)
        {
            var text = $"{constraint.Kind} ({string.Join(",", constraint.Columns)})";

            switch (constraint.Kind)
            {
                case ConstraintKind.ForeignKey:
                    text += $" -> {constraint.ReferencedSchema}.{constraint.ReferencedTable}" +
                            $" ({string.Join(",", constraint.ReferencedColumns)}) delete {constraint.OnDelete}" +
                            $" update {constraint.OnUpdate} full={constraint.MatchFull}";
                    break;
                case ConstraintKind.Check:
                    text = $"Check {ExpressionNormaliser.Normalise(constraint.Expression)}";
                    break;
                case ConstraintKind.PrimaryKey:
                case ConstraintKind.Unique:
                default:
                    break;
            }

            return $"{text} deferrable={constraint.Deferrable}/{constraint.InitiallyDeferred} " +
                   $"validated={constraint.Validated}";
        }

        private static void Indexes(List<SchemaDifference> differences, string name, RelationDescription expected,
            RelationDescription actual)
        {
            var left = expected.Indexes.Where(i => i.BackingConstraint == null).ToDictionary(i => i.Name);
            var right = actual.Indexes.Where(i => i.BackingConstraint == null).ToDictionary(i => i.Name);

            foreach (var index in left.Keys.Union(right.Keys).Order(StringComparer.Ordinal))
            {
                if (!left.TryGetValue(index, out var l) || !right.TryGetValue(index, out var r))
                {
                    differences.Add(new SchemaDifference(DifferenceFacet.Index, name, index,
                        left.TryGetValue(index, out var onLeft) ? Describe(onLeft) : SchemaDifference.Absent,
                        right.TryGetValue(index, out var onRight) ? Describe(onRight) : SchemaDifference.Absent));

                    continue;
                }

                Text(differences, DifferenceFacet.IndexDefinition, name, index, Describe(l), Describe(r));
                Text(differences, DifferenceFacet.IndexComment, name, index, l.Comment, r.Comment);
            }
        }

        private static string Describe(IndexDescription index)
        {
            var keys = string.Join(", ", index.Keys.Select(k =>
                (k.Column != null ? "col " + k.Column : "expr " + ExpressionNormaliser.Normalise(k.Expression)) +
                $" desc={k.Descending} nullsFirst={k.NullsFirst} opclass={k.OperatorClass} collate={k.Collation}"));

            return $"{(index.Unique ? "unique " : string.Empty)}{index.Method} ({keys}) " +
                   $"include ({string.Join(",", index.Include)}) where {ExpressionNormaliser.Normalise(index.Predicate)}" +
                   $"{(index.NullsNotDistinct ? " nulls not distinct" : string.Empty)}";
        }

        private static void Sets(List<SchemaDifference> differences, DifferenceFacet facet, string relation,
            IEnumerable<string> expected, IEnumerable<string> actual)
        {
            var left = expected.ToHashSet(StringComparer.Ordinal);
            var right = actual.ToHashSet(StringComparer.Ordinal);

            differences.AddRange(
                from item in left.Union(right).Order(StringComparer.Ordinal)
                let inLeft = left.Contains(item)
                let inRight = right.Contains(item)
                where inLeft != inRight
                select new SchemaDifference(facet, relation, item,
                    inLeft ? item : SchemaDifference.Absent, inRight ? item : SchemaDifference.Absent));
        }

        private static void Text(List<SchemaDifference> differences, DifferenceFacet facet, string relation,
            string subject, string? expected, string? actual)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                differences.Add(new SchemaDifference(facet, relation, subject, expected ?? SchemaDifference.Absent,
                    actual ?? SchemaDifference.Absent));
            }
        }
    }
}