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
    internal static class CommentHandler
    {
        public static FoldOutcome Apply(FoldState state, FoldContext context, CommentStmt comment)
        {
            var names = QualifiedNames.Names(comment.Object);
            var text = comment.Comment == string.Empty ? null : comment.Comment;

            return comment.Objtype switch
            {
                ObjectType.ObjectTable => Table(state, context, names, text),
                ObjectType.ObjectColumn => Column(state, context, names, text),
                ObjectType.ObjectIndex => Index(state, context, names, text),
                ObjectType.ObjectFunction when QualifiedNames.IsTemporarySchema(QualifiedNames.FromNames(names).Schema)
                    =>
                    Temporary(state),
                _ => state.Unhandled(context, UnhandledKind.UnsupportedComment, "COMMENT ON " + comment.Objtype)
            };
        }

        private static FoldOutcome Temporary(FoldState state)
        {
            state.Count("NoSchemaEffect:" + NoSchemaEffectReason.TemporaryObject);

            return FoldOutcome.NoSchemaEffect;
        }

        private static FoldOutcome Table(FoldState state, FoldContext context, IReadOnlyList<string> names,
            string? text)
        {
            var (declaredSchema, name) = QualifiedNames.FromNames(names);

            if (state.IsTemporary(declaredSchema, name))
            {
                return Temporary(state);
            }

            var schema = QualifiedNames.Resolve(declaredSchema);

            if (state.Find(schema, name) == null)
            {
                return state.Unhandled(context, UnhandledKind.UnknownRelation, $"{schema}.{name}");
            }

            state.Update(schema, name, r => r with { Comment = text });

            return FoldOutcome.Applied;
        }

        private static FoldOutcome Column(FoldState state, FoldContext context, IReadOnlyList<string> names,
            string? text)
        {
            if (names.Count < 2)
            {
                return state.Unhandled(context, UnhandledKind.UnsupportedComment, "COMMENT ON COLUMN without a table");
            }

            var column = names[^1];
            var (declaredSchema, table) = QualifiedNames.FromNames([.. names.Take(names.Count - 1)]);

            if (state.IsTemporary(declaredSchema, table))
            {
                return Temporary(state);
            }

            var schema = QualifiedNames.Resolve(declaredSchema);
            var relation = state.Find(schema, table);

            if (relation == null)
            {
                return state.Unhandled(context, UnhandledKind.UnknownRelation, $"{schema}.{table}");
            }

            if (relation.Columns.All(c => c.Name != column))
            {
                return state.Unhandled(context, UnhandledKind.UnknownColumn, $"{table}.{column}");
            }

            state.Put(relation with
            {
                Columns = [.. relation.Columns.Select(c => c.Name == column ? c with { Comment = text } : c)]
            });

            return FoldOutcome.Applied;
        }

        private static FoldOutcome Index(FoldState state, FoldContext context, IReadOnlyList<string> names,
            string? text)
        {
            var (declaredSchema, name) = QualifiedNames.FromNames(names);
            var schema = QualifiedNames.Resolve(declaredSchema);
            var found = state.FindIndex(schema, name);

            if (found == null)
            {
                return state.Unhandled(context, UnhandledKind.UnknownIndex, $"{schema}.{name}");
            }

            state.Put(found.Value.Relation with
            {
                Indexes =
                [
                    .. found.Value.Relation.Indexes.Select(i => i.Name == name ? i with { Comment = text } : i)
                ]
            });

            return FoldOutcome.Applied;
        }
    }
}