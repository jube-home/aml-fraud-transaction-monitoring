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

using System.Text;
using Jube.Schema.Fold.Catalogue.Models;
using Jube.Schema.Fold.Models;

namespace Jube.Schema.Fold.Catalogue
{
    public static class CatalogueSnapshotFolder
    {
        public static SchemaDescription Fold(CatalogueSnapshot snapshot)
        {
            var fold = new SchemaFold();
            var ordinal = 0;

            foreach (var schema in snapshot.Schemas.Where(s => s != "public"))
            {
                Apply($"CREATE SCHEMA {Quote(schema)}");
            }

            foreach (var extension in snapshot.Extensions)
            {
                Apply($"CREATE EXTENSION {Quote(extension)}");
            }

            var columns = snapshot.Columns.GroupBy(c => (c.Schema, c.Table))
                .ToDictionary(g => g.Key, g => g.OrderBy(c => c.Position).ToList());

            foreach (var relation in snapshot.Relations.Where(r => r.ParentName == null)
                         .OrderBy(r => r.Schema, StringComparer.Ordinal).ThenBy(r => r.Name, StringComparer.Ordinal))
            {
                Apply(Table(relation, columns.GetValueOrDefault((relation.Schema, relation.Name)) ?? []));
            }

            foreach (var partition in snapshot.Relations.Where(r => r.ParentName != null)
                         .OrderBy(r => r.Schema, StringComparer.Ordinal).ThenBy(r => r.Name, StringComparer.Ordinal))
            {
                Apply(Partition(partition));
            }

            foreach (var constraint in snapshot.Constraints.OrderBy(c => c.Schema, StringComparer.Ordinal)
                         .ThenBy(c => c.Table, StringComparer.Ordinal).ThenBy(c => c.Name, StringComparer.Ordinal))
            {
                Apply($"ALTER TABLE {Name(constraint.Schema, constraint.Table)} ADD CONSTRAINT " +
                      $"{Quote(constraint.Name)} {constraint.Definition}");
            }

            foreach (var index in snapshot.Indexes.OrderBy(i => i.Schema, StringComparer.Ordinal)
                         .ThenBy(i => i.Name, StringComparer.Ordinal))
            {
                Apply(index.Definition);

                if (index.Comment != null)
                {
                    Apply($"COMMENT ON INDEX {Name(index.Schema, index.Name)} IS {Literal(index.Comment)}");
                }
            }

            foreach (var relation in snapshot.Relations.OrderBy(r => r.Schema, StringComparer.Ordinal)
                         .ThenBy(r => r.Name, StringComparer.Ordinal))
            {
                if (relation.Comment != null)
                {
                    Apply($"COMMENT ON TABLE {Name(relation.Schema, relation.Name)} IS {Literal(relation.Comment)}");
                }
            }

            foreach (var column in snapshot.Columns.Where(c => c.Comment != null)
                         .OrderBy(c => c.Schema, StringComparer.Ordinal).ThenBy(c => c.Table, StringComparer.Ordinal)
                         .ThenBy(c => c.Position))
            {
                Apply($"COMMENT ON COLUMN {Name(column.Schema, column.Table)}.{Quote(column.Name)} IS " +
                      Literal(column.Comment!));
            }

            return fold.Describe();

            void Apply(string text)
            {
                ordinal++;

                fold.Apply(new FoldStatement(0, "catalogue", ordinal, text));
            }
        }

        private static string Table(CatalogueRelationRow relation, IReadOnlyList<CatalogueColumnRow> columns)
        {
            var builder = new StringBuilder();

            builder.Append("CREATE TABLE ").Append(Name(relation.Schema, relation.Name)).Append(" (");
            builder.Append(string.Join(", ", columns.Select(Column)));
            builder.Append(')');

            if (relation.PartitionKey != null)
            {
                builder.Append(" PARTITION BY ").Append(relation.PartitionKey);
            }

            Options(builder, relation);

            return builder.ToString();
        }

        private static string Partition(CatalogueRelationRow relation)
        {
            var builder = new StringBuilder();

            builder.Append("CREATE TABLE ").Append(Name(relation.Schema, relation.Name)).Append(" PARTITION OF ")
                .Append(Name(relation.ParentSchema!, relation.ParentName!)).Append(' ')
                .Append(relation.PartitionBound);

            Options(builder, relation);

            return builder.ToString();
        }

        private static void Options(StringBuilder builder, CatalogueRelationRow relation)
        {
            if (relation.StorageOptions.Count > 0)
            {
                builder.Append(" WITH (").Append(string.Join(", ", relation.StorageOptions)).Append(')');
            }
        }

        private static string Column(CatalogueColumnRow column)
        {
            var builder = new StringBuilder();

            builder.Append(Quote(column.Name)).Append(' ').Append(column.Type);

            if (column.Identity != '\0' && column.Identity != ' ')
            {
                builder.Append(column.Identity == 'a'
                    ? " GENERATED ALWAYS AS IDENTITY"
                    : " GENERATED BY DEFAULT AS IDENTITY");
            }
            else if (column.Generated == 's')
            {
                builder.Append(" GENERATED ALWAYS AS (").Append(column.Default).Append(") STORED");
            }
            else if (column.Default != null)
            {
                builder.Append(" DEFAULT ").Append(column.Default);
            }

            if (column.NotNull)
            {
                builder.Append(" NOT NULL");
            }

            return builder.ToString();
        }

        private static string Name(string schema, string name)
        {
            return Quote(schema) + "." + Quote(name);
        }

        private static string Quote(string identifier)
        {
            return "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        }

        private static string Literal(string text)
        {
            return "'" + text.Replace("'", "''", StringComparison.Ordinal) + "'";
        }
    }
}
