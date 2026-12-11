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

using Jube.Schema.DoBlocks.Functions;
using Jube.Schema.Fold.Models;

namespace Jube.Schema.DoBlocks.Catalogue
{
    internal static class IndexDefinitionRenderer
    {
        public static string Render(RelationDescription relation, IndexDescription index)
        {
            var keys = string.Join(", ", index.Keys.Select(Key));

            var text = $"CREATE {(index.Unique ? "UNIQUE " : string.Empty)}INDEX " +
                       $"{PostgresQuoting.QuoteIdentifier(index.Name)} ON " +
                       $"{PostgresQuoting.QuoteIdentifier(relation.Schema)}.{PostgresQuoting.QuoteIdentifier(relation.Name)} " +
                       $"USING {index.Method} ({keys})";

            if (index.Include.Length > 0)
            {
                text += " INCLUDE (" + string.Join(", ", index.Include.Select(PostgresQuoting.QuoteIdentifier)) + ")";
            }

            if (index.Predicate != null)
            {
                text += " WHERE (" + index.Predicate + ")";
            }

            return text;
        }

        private static string Key(IndexKeyDescription key)
        {
            var text = key.Column != null ? PostgresQuoting.QuoteIdentifier(key.Column) : "(" + key.Expression + ")";

            if (key.Collation != null)
            {
                text += " COLLATE " + key.Collation;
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
