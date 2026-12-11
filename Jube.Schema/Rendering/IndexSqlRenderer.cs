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

using Jube.Schema.Fold.Models;

namespace Jube.Schema.Rendering
{
    public static class IndexSqlRenderer
    {
        public static string Statement(RelationDescription relation, IndexDescription index)
        {
            var text = $"CREATE {(index.Unique ? "UNIQUE " : string.Empty)}INDEX {SqlSyntax.Identifier(index.Name)} " +
                       $"ON {SqlSyntax.Relation(relation.Schema, relation.Name)} USING {index.Method} " +
                       $"({string.Join(", ", index.Keys.Select(Key))})";

            if (index.Include.Length > 0)
            {
                text += $" INCLUDE ({SqlSyntax.IdentifierList(index.Include)})";
            }

            if (index.NullsNotDistinct)
            {
                text += " NULLS NOT DISTINCT";
            }

            if (index.Predicate != null)
            {
                text += " WHERE " + index.Predicate;
            }

            return text + ";";
        }

        private static string Key(IndexKeyDescription key)
        {
            var text = key.Column != null ? SqlSyntax.Identifier(key.Column) : $"({key.Expression})";

            if (key.Collation != null)
            {
                text += " COLLATE " + string.Join(".", key.Collation.Split('.').Select(SqlSyntax.Identifier));
            }

            if (key.OperatorClass != null)
            {
                text += " " + key.OperatorClass;
            }

            if (key.Descending)
            {
                text += " DESC";
            }

            if (key.NullsFirst != key.Descending)
            {
                text += key.NullsFirst ? " NULLS FIRST" : " NULLS LAST";
            }

            return text;
        }
    }
}
