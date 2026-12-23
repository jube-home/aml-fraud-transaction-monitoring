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
    internal static class DropHandler
    {
        public static FoldOutcome Apply(FoldState state, FoldContext context, DropStmt drop)
        {
            var worst = FoldOutcome.NoSchemaEffect;

            foreach (var outcome in drop.Objects.Select(item => drop.RemoveType switch
                     {
                         ObjectType.ObjectTable => Table(state, context, drop, QualifiedNames.Names(item)),
                         ObjectType.ObjectIndex => Index(state, context, drop, QualifiedNames.Names(item)),
                         ObjectType.ObjectExtension => Extension(state, QualifiedNames.Names(item)),
                         ObjectType.ObjectSchema => Schema(state, QualifiedNames.Names(item)),
                         ObjectType.ObjectFunction => Function(state, context, QualifiedNames.Names(item)),
                         _ => state.Unhandled(context, UnhandledKind.UnsupportedDrop, "DROP " + drop.RemoveType)
                     }))
            {
                if (outcome > worst)
                {
                    worst = outcome;
                }
            }

            return worst;
        }

        private static FoldOutcome Table(FoldState state, FoldContext context, DropStmt drop,
            IReadOnlyList<string> names)
        {
            var (declaredSchema, name) = QualifiedNames.FromNames(names);

            if (state.IsTemporary(declaredSchema, name))
            {
                state.RemoveTemporary(name);
                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.TemporaryObject);

                return FoldOutcome.NoSchemaEffect;
            }

            var schema = QualifiedNames.Resolve(declaredSchema);

            if (state.Find(schema, name) == null)
            {
                if (!drop.MissingOk)
                {
                    return state.Unhandled(context, UnhandledKind.UnknownRelation, $"{schema}.{name}");
                }

                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            foreach (var child in state.Relations
                         .Where(r => r.PartitionOfSchema == schema && r.PartitionOf == name).ToList())
            {
                state.Remove(child.Schema, child.Name);
            }

            state.Remove(schema, name);

            Dependents.DropForeignKeysReferencing(state, schema, name, _ => true);

            return FoldOutcome.Applied;
        }

        private static FoldOutcome Index(FoldState state, FoldContext context, DropStmt drop,
            IReadOnlyList<string> names)
        {
            var (declaredSchema, name) = QualifiedNames.FromNames(names);

            if (QualifiedNames.IsTemporarySchema(declaredSchema))
            {
                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.TemporaryObject);

                return FoldOutcome.NoSchemaEffect;
            }

            var schema = QualifiedNames.Resolve(declaredSchema);
            var found = state.FindIndex(schema, name);

            if (found == null)
            {
                if (!drop.MissingOk)
                {
                    return state.Unhandled(context, UnhandledKind.UnknownIndex, $"{schema}.{name}");
                }

                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            if (found.Value.Index.BackingConstraint != null)
            {
                return state.Unhandled(context, UnhandledKind.UnsupportedDrop,
                    $"DROP INDEX of {name}, which backs constraint {found.Value.Index.BackingConstraint}");
            }

            state.Put(found.Value.Relation with
            {
                Indexes = [.. found.Value.Relation.Indexes.Where(i => i.Name != name)]
            });

            return FoldOutcome.Applied;
        }

        private static FoldOutcome Extension(FoldState state, IReadOnlyList<string> names)
        {
            var name = names.Count > 0 ? names[^1] : string.Empty;

            if (!state.HasExtension(name))
            {
                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            state.RemoveExtension(name);

            return FoldOutcome.Applied;
        }

        private static FoldOutcome Schema(FoldState state, IReadOnlyList<string> names)
        {
            var name = names.Count > 0 ? names[^1] : string.Empty;

            if (!state.HasSchema(name))
            {
                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            state.RemoveSchema(name);

            foreach (var relation in state.Relations.Where(r => r.Schema == name).ToList())
            {
                state.Remove(relation.Schema, relation.Name);
            }

            return FoldOutcome.Applied;
        }

        private static FoldOutcome Function(FoldState state, FoldContext context, IReadOnlyList<string> names)
        {
            var (schema, name) = QualifiedNames.FromNames(names);

            if (!QualifiedNames.IsTemporarySchema(schema))
            {
                return state.Unhandled(context, UnhandledKind.UnsupportedDrop, $"DROP FUNCTION {name}");
            }

            state.Count("NoSchemaEffect:" + NoSchemaEffectReason.TemporaryObject);

            return FoldOutcome.NoSchemaEffect;
        }
    }
}