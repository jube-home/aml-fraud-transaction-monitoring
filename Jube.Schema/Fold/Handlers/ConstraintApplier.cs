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

using Jube.Schema.Fold.Describers;
using Jube.Schema.Fold.Models;
using PgSqlParser;

namespace Jube.Schema.Fold.Handlers
{
    internal static class ConstraintApplier
    {
        public static (RelationDescription Relation, FoldOutcome? Failure) Add(FoldState state, FoldContext context,
            RelationDescription relation, Constraint constraint, IReadOnlyList<string> contextColumns)
        {
            var (description, include, unsupported) = ConstraintDescriber.Describe(constraint, relation.Name,
                contextColumns,
                name => state.IndexNameInUse(relation.Schema, name) || relation.Indexes.Any(i => i.Name == name),
                name => relation.Constraints.Any(c => c.Name == name));

            if (description == null)
            {
                return (relation,
                    state.Unhandled(context, UnhandledKind.UnsupportedConstruct, unsupported ?? string.Empty));
            }

            var descriptionName = description.Name;

            if (relation.Constraints.Any(c => c.Name == descriptionName) ||
                (description.Kind is ConstraintKind.PrimaryKey or ConstraintKind.Unique &&
                 (state.IndexNameInUse(relation.Schema, descriptionName) ||
                  relation.Indexes.Any(i => i.Name == descriptionName))))
            {
                return (relation, state.Unhandled(context, UnhandledKind.ObjectAlreadyExists,
                    $"constraint {description.Name} on {relation.Name}"));
            }

            if (description.Kind != ConstraintKind.ForeignKey && relation.Kind != RelationKind.Partition)
            {
                var missing = description.Columns.Concat(include)
                    .FirstOrDefault(c => relation.Columns.All(x => x.Name != c));

                if (missing != null)
                {
                    return (relation, state.Unhandled(context, UnhandledKind.UnknownColumn,
                        $"{relation.Name}.{missing} in constraint {description.Name}"));
                }
            }

            if (description.Kind == ConstraintKind.ForeignKey)
            {
                description = ResolveReferencedColumns(state, description);
            }

            var updated = relation with { Constraints = relation.Constraints.Add(description) };

            if (description.Kind is ConstraintKind.PrimaryKey or ConstraintKind.Unique)
            {
                updated = updated with { Indexes = updated.Indexes.Add(IndexDescriber.Backing(description, include)) };
            }

            if (description.Kind == ConstraintKind.PrimaryKey)
            {
                updated = updated with
                {
                    Columns =
                    [
                        .. updated.Columns.Select(c =>
                            description.Columns.Contains(c.Name) ? c with { NotNull = true } : c)
                    ]
                };
            }

            return (updated, null);
        }

        private static ConstraintDescription ResolveReferencedColumns(FoldState state,
            ConstraintDescription description)
        {
            if (description.ReferencedColumns.Length > 0 || description.ReferencedTable == null)
            {
                return description;
            }

            var referenced = state.Find(description.ReferencedSchema ?? QualifiedNames.DefaultSchema,
                description.ReferencedTable);

            var key = referenced?.Constraints.FirstOrDefault(c => c.Kind == ConstraintKind.PrimaryKey);

            return key == null ? description : description with { ReferencedColumns = key.Columns };
        }

        public static RelationDescription Remove(RelationDescription relation, string name)
        {
            return relation with
            {
                Constraints = [.. relation.Constraints.Where(c => c.Name != name)],
                Indexes = [.. relation.Indexes.Where(i => i.BackingConstraint != name)]
            };
        }
    }
}