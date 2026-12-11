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
    internal static class RenameHandler
    {
        public static FoldOutcome Apply(FoldState state, FoldContext context, RenameStmt rename)
        {
            var (declaredSchema, name) = rename.Relation == null
                ? (null, string.Empty)
                : QualifiedNames.FromRangeVar(rename.Relation);

            if (rename.Relation != null && state.IsTemporary(declaredSchema, name))
            {
                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.TemporaryObject);

                return FoldOutcome.NoSchemaEffect;
            }

            var schema = QualifiedNames.Resolve(declaredSchema);

            return rename.RenameType switch
            {
                ObjectType.ObjectTable => Table(state, context, rename, schema, name),
                ObjectType.ObjectColumn => Column(state, context, rename, schema, name),
                ObjectType.ObjectIndex => Index(state, context, rename, schema, name),
                ObjectType.ObjectTabconstraint => Constraint(state, context, rename, schema, name),
                _ => state.Unhandled(context, UnhandledKind.UnsupportedRename, "RENAME " + rename.RenameType)
            };
        }

        private static FoldOutcome Missing(FoldState state, FoldContext context, RenameStmt rename, string detail)
        {
            if (!rename.MissingOk)
            {
                return state.Unhandled(context, UnhandledKind.UnknownRelation, detail);
            }

            state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

            return FoldOutcome.NoSchemaEffect;
        }

        private static FoldOutcome Table(FoldState state, FoldContext context, RenameStmt rename, string schema,
            string name)
        {
            var relation = state.Find(schema, name);

            if (relation == null)
            {
                return Missing(state, context, rename, $"{schema}.{name}");
            }

            if (state.Find(schema, rename.Newname) != null)
            {
                return state.Unhandled(context, UnhandledKind.ObjectAlreadyExists, $"{schema}.{rename.Newname}");
            }

            state.Remove(schema, name);
            state.Put(relation with { Name = rename.Newname });

            foreach (var other in state.Relations.ToList())
            {
                var changed = other;

                if (other.PartitionOfSchema == schema && other.PartitionOf == name)
                {
                    changed = changed with { PartitionOf = rename.Newname };
                }

                if (changed.Constraints.Any(c => c.ReferencedSchema == schema && c.ReferencedTable == name))
                {
                    changed = changed with
                    {
                        Constraints =
                        [
                            .. changed.Constraints.Select(c =>
                                c.ReferencedSchema == schema && c.ReferencedTable == name
                                    ? c with { ReferencedTable = rename.Newname }
                                    : c)
                        ]
                    };
                }

                if (!ReferenceEquals(changed, other))
                {
                    state.Put(changed);
                }
            }

            return FoldOutcome.Applied;
        }

        private static FoldOutcome Column(FoldState state, FoldContext context, RenameStmt rename, string schema,
            string table)
        {
            var relation = state.Find(schema, table);

            if (relation == null)
            {
                return Missing(state, context, rename, $"{schema}.{table}");
            }

            if (relation.Columns.All(c => c.Name != rename.Subname))
            {
                if (!rename.MissingOk)
                {
                    return state.Unhandled(context, UnhandledKind.UnknownColumn, $"{table}.{rename.Subname}");
                }

                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            if (relation.Columns.Any(c => c.Name == rename.Newname))
            {
                return state.Unhandled(context, UnhandledKind.ObjectAlreadyExists, $"column {table}.{rename.Newname}");
            }

            state.Put(Dependents.RenameColumn(state, relation, rename.Subname, rename.Newname));

            return FoldOutcome.Applied;
        }

        private static FoldOutcome Index(FoldState state, FoldContext context, RenameStmt rename, string schema,
            string name)
        {
            var found = state.FindIndex(schema, name);

            if (found == null)
            {
                if (!rename.MissingOk)
                {
                    return state.Unhandled(context, UnhandledKind.UnknownIndex, $"{schema}.{name}");
                }

                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            var (relation, index) = found.Value;

            if (state.IndexNameInUse(schema, rename.Newname))
            {
                return state.Unhandled(context, UnhandledKind.ObjectAlreadyExists, $"index {schema}.{rename.Newname}");
            }

            var constraint = index.BackingConstraint;

            state.Put(relation with
            {
                Indexes =
                [
                    .. relation.Indexes.Select(i => i.Name == name
                        ? i with
                        {
                            Name = rename.Newname,
                            BackingConstraint = constraint == null ? null : rename.Newname
                        }
                        : i)
                ],
                Constraints =
                [
                    .. relation.Constraints.Select(c => constraint != null && c.Name == constraint
                        ? c with { Name = rename.Newname }
                        : c)
                ]
            });

            return FoldOutcome.Applied;
        }

        private static FoldOutcome Constraint(FoldState state, FoldContext context, RenameStmt rename, string schema,
            string table)
        {
            var relation = state.Find(schema, table);

            if (relation == null)
            {
                return Missing(state, context, rename, $"{schema}.{table}");
            }

            if (relation.Constraints.All(c => c.Name != rename.Subname))
            {
                return state.Unhandled(context, UnhandledKind.UnknownConstraint, $"{table}.{rename.Subname}");
            }

            state.Put(relation with
            {
                Constraints =
                [
                    .. relation.Constraints.Select(c => c.Name == rename.Subname ? c with { Name = rename.Newname } : c)
                ],
                Indexes =
                [
                    .. relation.Indexes.Select(i => i.BackingConstraint == rename.Subname
                        ? i with { Name = rename.Newname, BackingConstraint = rename.Newname }
                        : i)
                ]
            });

            return FoldOutcome.Applied;
        }
    }
}
