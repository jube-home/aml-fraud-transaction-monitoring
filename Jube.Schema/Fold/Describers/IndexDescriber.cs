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
using PgSqlParser;

namespace Jube.Schema.Fold.Describers
{
    internal static class IndexDescriber
    {
        public static IndexDescription FromStatement(IndexStmt statement, string name)
        {
            var keys = ImmutableArray.CreateBuilder<IndexKeyDescription>();
            var references = new List<string>();

            foreach (var element in statement.IndexParams.Select(p => p.IndexElem))
            {
                var descending = element.Ordering == SortByDir.SortbyDesc;

                var nullsFirst = element.NullsOrdering switch
                {
                    SortByNulls.First => true,
                    SortByNulls.Last => false,
                    _ => descending
                };

                var operatorClass = element.Opclass.Count > 0
                    ? string.Join(".", element.Opclass.Select(c => c.String.Sval).Where(n => n != "pg_catalog"))
                    : null;

                var collation = element.Collation.Count > 0
                    ? string.Join(".", element.Collation.Select(c => c.String.Sval))
                    : null;

                if (element.Name != string.Empty)
                {
                    references.Add(element.Name);
                    keys.Add(new IndexKeyDescription(element.Name, null, descending, nullsFirst, operatorClass,
                        collation));
                }
                else
                {
                    references.AddRange(ExpressionReferences.Columns(element.Expr));
                    keys.Add(new IndexKeyDescription(null, ExpressionText.Render(element.Expr), descending,
                        nullsFirst, operatorClass, collation));
                }
            }

            var include = statement.IndexIncludingParams.Select(p => p.IndexElem.Name).ToImmutableArray();

            references.AddRange(include);

            if (statement.WhereClause == null)
            {
                return Describe(null);
            }

            var predicate = ExpressionText.Render(statement.WhereClause);
            references.AddRange(ExpressionReferences.Columns(statement.WhereClause));

            return Describe(predicate);

            IndexDescription Describe(string? where)
            {
                return new IndexDescription(name, statement.Unique, statement.AccessMethod, keys.ToImmutable(),
                    include, where, [.. references.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)],
                    null, statement.NullsNotDistinct, null);
            }
        }

        public static IndexDescription Backing(ConstraintDescription constraint, ImmutableArray<string> include)
        {
            return new IndexDescription(constraint.Name, true, "btree",
                [.. constraint.Columns.Select(c => new IndexKeyDescription(c, null, false, false, null, null))],
                include, null,
                [.. constraint.Columns.Concat(include).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)],
                constraint.Name, false, null);
        }
    }
}