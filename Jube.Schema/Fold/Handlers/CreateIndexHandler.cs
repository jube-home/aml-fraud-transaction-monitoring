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
    internal static class CreateIndexHandler
    {
        public static FoldOutcome Apply(FoldState state, FoldContext context, IndexStmt statement)
        {
            var (declaredSchema, table) = QualifiedNames.FromRangeVar(statement.Relation);

            if (state.IsTemporary(declaredSchema, table))
            {
                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.TemporaryObject);

                return FoldOutcome.NoSchemaEffect;
            }

            var schema = QualifiedNames.Resolve(declaredSchema);
            var relation = state.Find(schema, table);

            if (relation == null)
            {
                return state.Unhandled(context, UnhandledKind.UnknownRelation, $"{schema}.{table}");
            }

            if (statement.Options.Count > 0 || statement.TableSpace != string.Empty ||
                statement.ExcludeOpNames.Count > 0 || statement.Deferrable || statement.Isconstraint)
            {
                return state.Unhandled(context, UnhandledKind.UnsupportedConstruct,
                    "index with WITH options, a tablespace, exclusion or constraint semantics");
            }

            var name = statement.Idxname != string.Empty
                ? statement.Idxname
                : ObjectNaming.Choose(table, ObjectNaming.ColumnAddition(statement.IndexParams.Select(ColumnName)),
                    "idx", candidate => state.IndexNameInUse(schema, candidate));

            if (state.IndexNameInUse(schema, name))
            {
                if (!statement.IfNotExists)
                {
                    return state.Unhandled(context, UnhandledKind.ObjectAlreadyExists, $"index {schema}.{name}");
                }

                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            var index = IndexDescriber.FromStatement(statement, name);

            if (relation.Kind != RelationKind.Partition)
            {
                var missing = index.ReferencedColumns.FirstOrDefault(c => relation.Columns.All(x => x.Name != c));

                if (missing != null)
                {
                    return state.Unhandled(context, UnhandledKind.UnknownColumn, $"{table}.{missing} in index {name}");
                }
            }

            state.Put(relation with { Indexes = relation.Indexes.Add(index) });

            return FoldOutcome.Applied;
        }

        private static string ColumnName(Node parameter)
        {
            var element = parameter.IndexElem;

            if (element.Name != string.Empty)
            {
                return element.Name;
            }

            return element.Expr.NodeCase == Node.NodeOneofCase.FuncCall
                ? element.Expr.FuncCall.Funcname.Last().String.Sval
                : "expr";
        }
    }
}
