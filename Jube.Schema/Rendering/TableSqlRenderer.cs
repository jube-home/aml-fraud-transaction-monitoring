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
using System.Text;
using Jube.Schema.Fold.Models;
using Jube.Schema.Rendering.Models;

namespace Jube.Schema.Rendering
{
    public static class TableSqlRenderer
    {
        public const int ColumnsPerBlock = 25;

        public static RenderedTable Render(RelationDescription relation, IEnumerable<RelationDescription> partitions)
        {
            var columnBlocks = relation.Columns.Length > ColumnsPerBlock
                ? SplitColumns(relation)
                : [new SqlBlock(string.Empty, SingleStatement(relation))];

            var children = partitions.OrderBy(p => p.Name, StringComparer.Ordinal)
                .Select(p => new SqlBlock(string.Empty, PartitionBlock(p))).ToImmutableArray();

            var indexLines = IndexLines(relation);

            var indexBlock = indexLines == null ? null : new SqlBlock(string.Empty, indexLines);

            return new RenderedTable([.. columnBlocks], children, indexBlock);
        }

        public static string PartitionBlock(RelationDescription partition)
        {
            var builder = new StringBuilder(PartitionStatement(partition)).Append('\n');

            Comment(builder, partition);

            var indexes = IndexLines(partition);

            if (indexes != null)
            {
                builder.Append(indexes).Append('\n');
            }

            return builder.ToString().TrimEnd('\n');
        }

        public static string? IndexLines(RelationDescription relation)
        {
            var indexes = relation.Indexes.Where(i => i.BackingConstraint == null)
                .OrderBy(i => i.Name, StringComparer.Ordinal).ToList();

            if (indexes.Count == 0)
            {
                return null;
            }

            var builder = new StringBuilder();

            foreach (var index in indexes)
            {
                builder.Append(IndexSqlRenderer.Statement(relation, index)).Append('\n');

                if (index.Comment != null)
                {
                    builder.Append("COMMENT ON INDEX ").Append(SqlSyntax.Relation(relation.Schema, index.Name))
                        .Append(" IS ").Append(SqlSyntax.Literal(index.Comment)).Append(";\n");
                }
            }

            return builder.ToString().TrimEnd('\n');
        }

        public static string PartitionStatement(RelationDescription partition)
        {
            var text = $"CREATE TABLE {SqlSyntax.Relation(partition.Schema, partition.Name)} PARTITION OF " +
                       $"{SqlSyntax.Relation(partition.PartitionOfSchema ?? "public", partition.PartitionOf!)} " +
                       partition.PartitionBound;

            if (partition.StorageOptions.Length > 0)
            {
                text += $" WITH ({string.Join(", ", partition.StorageOptions)})";
            }

            return text + ";";
        }

        private static string SingleStatement(RelationDescription relation)
        {
            var builder = new StringBuilder();
            var unvalidated = relation.Constraints.Where(c => !c.Validated).ToList();

            List<(string Text, string? Comment)> elements =
            [
                .. relation.Columns.Select(column => (ColumnSqlRenderer.Definition(relation, column), column.Comment)),
                .. relation.Constraints.Where(c => c.Validated)
                    .Select(constraint => (ConstraintSqlRenderer.Definition(relation, constraint), (string?)null))
            ];

            builder.Append("CREATE TABLE ").Append(SqlSyntax.Relation(relation.Schema, relation.Name)).Append(" (\n");

            Elements(builder, elements, "    ");

            builder.Append(')');

            Tail(builder, relation);

            builder.Append(";\n");

            Comment(builder, relation);

            foreach (var constraint in unvalidated)
            {
                builder.Append("ALTER TABLE ").Append(SqlSyntax.Relation(relation.Schema, relation.Name))
                    .Append(" ADD ").Append(ConstraintSqlRenderer.Definition(relation, constraint))
                    .Append(" NOT VALID;\n");
            }

            return builder.ToString().TrimEnd('\n');
        }

        private static ImmutableArray<SqlBlock> SplitColumns(RelationDescription relation)
        {
            var count = (int)Math.Ceiling(relation.Columns.Length / (double)ColumnsPerBlock);
            var size = (int)Math.Ceiling(relation.Columns.Length / (double)count);
            var blocks = ImmutableArray.CreateBuilder<SqlBlock>();
            var total = relation.Columns.Length;
            var name = SqlSyntax.Relation(relation.Schema, relation.Name);

            for (var block = 0; block < count; block++)
            {
                var slice = relation.Columns.Skip(block * size).Take(size).ToList();
                // codeql[cs/stringbuilder-creation-in-loop]
                var builder = new StringBuilder();
                var elements = slice.Select(c => (ColumnSqlRenderer.Definition(relation, c), c.Comment)).ToList();

                if (block == 0)
                {
                    builder.Append("CREATE TABLE ").Append(name).Append(" (\n");

                    Elements(builder, elements, "    ");

                    builder.Append(')');

                    Tail(builder, relation);

                    builder.Append(";\n");

                    Comment(builder, relation);
                }
                else
                {
                    foreach (var column in slice)
                    {
                        builder.Append("ALTER TABLE ").Append(name).Append(" ADD COLUMN ")
                            .Append(ColumnSqlRenderer.Definition(relation, column)).Append(";\n");

                        Lines(builder, column.Comment, string.Empty);
                    }
                }

                var first = block * size + 1;
                var last = block * size + slice.Count;

                blocks.Add(new SqlBlock($"Columns {first} to {last} of {total}.", builder.ToString().TrimEnd('\n')));
            }

            if (relation.Constraints.Length <= 0)
            {
                return blocks.ToImmutable();
            }

            var constraints = new StringBuilder();

            foreach (var constraint in relation.Constraints)
            {
                constraints.Append("ALTER TABLE ").Append(name).Append(" ADD ")
                    .Append(ConstraintSqlRenderer.Definition(relation, constraint))
                    .Append(constraint.Validated ? string.Empty : " NOT VALID").Append(";\n");
            }

            blocks.Add(new SqlBlock("Constraints.", constraints.ToString().TrimEnd('\n')));

            return blocks.ToImmutable();
        }

        private static void Elements(StringBuilder builder, IReadOnlyList<(string Text, string? Comment)> elements,
            string indent)
        {
            for (var position = 0; position < elements.Count; position++)
            {
                builder.Append(indent).Append(elements[position].Text)
                    .Append(position < elements.Count - 1 ? ",\n" : "\n");

                Lines(builder, elements[position].Comment, indent);
            }
        }

        private static void Lines(StringBuilder builder, string? comment, string indent)
        {
            if (comment == null)
            {
                return;
            }

            foreach (var line in comment.Split('\n'))
            {
                builder.Append(indent).Append(line.Length == 0 ? "--" : "-- " + line).Append('\n');
            }
        }

        private static void Tail(StringBuilder builder, RelationDescription relation)
        {
            if (relation.PartitionKey != null)
            {
                builder.Append(" PARTITION BY ").Append(relation.PartitionKey);
            }

            if (relation.StorageOptions.Length > 0)
            {
                builder.Append(" WITH (").Append(string.Join(", ", relation.StorageOptions)).Append(')');
            }
        }

        private static void Comment(StringBuilder builder, RelationDescription relation)
        {
            if (relation.Comment != null)
            {
                builder.Append("COMMENT ON TABLE ").Append(SqlSyntax.Relation(relation.Schema, relation.Name))
                    .Append(" IS ").Append(SqlSyntax.Literal(relation.Comment)).Append(";\n");
            }
        }
    }
}