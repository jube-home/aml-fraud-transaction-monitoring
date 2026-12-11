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
using Jube.Schema.Fold.Models;

namespace Jube.Schema.Fold.Serialisation
{
    public static class CanonicalSchemaSerialiser
    {
        public static string Serialise(SchemaDescription description)
        {
            var builder = new StringBuilder();

            Relations(builder, description);
            Diagnostics(builder, description);

            return builder.ToString();
        }

        public static string SerialiseRelations(SchemaDescription description)
        {
            var builder = new StringBuilder();

            Relations(builder, description);

            return builder.ToString();
        }

        public static string SerialiseRelation(RelationDescription relation)
        {
            var builder = new StringBuilder();

            Relation(builder, relation);

            return builder.ToString();
        }

        private static void Relations(StringBuilder builder, SchemaDescription description)
        {
            foreach (var schema in description.Schemas)
            {
                builder.Append("schema ").Append(Quote(schema)).Append('\n');
            }

            foreach (var extension in description.Extensions)
            {
                builder.Append("extension ").Append(Quote(extension)).Append('\n');
            }

            foreach (var relation in description.Relations)
            {
                Relation(builder, relation);
            }
        }

        private static void Relation(StringBuilder builder, RelationDescription relation)
        {
            builder.Append("relation ").Append(Name(relation.Schema, relation.Name)).Append(" kind=")
                .Append(relation.Kind.ToString().ToLowerInvariant()).Append('\n');

            if (relation.PartitionOf != null)
            {
                builder.Append("  partition of ").Append(Name(relation.PartitionOfSchema!, relation.PartitionOf))
                    .Append(' ').Append(Line(relation.PartitionBound)).Append('\n');
            }

            if (relation.PartitionKey != null)
            {
                builder.Append("  partition by ").Append(Line(relation.PartitionKey)).Append('\n');
            }

            if (relation.StorageOptions.Length > 0)
            {
                builder.Append("  with (").Append(string.Join(", ", relation.StorageOptions)).Append(")\n");
            }

            Comment(builder, "  ", relation.Comment);

            var position = 0;

            foreach (var column in relation.Columns)
            {
                position++;

                builder.Append("  column ").Append(position).Append(' ').Append(Quote(column.Name)).Append(' ')
                    .Append(column.Type).Append(column.NotNull ? " not null" : " null");

                if (column.Identity != IdentityKind.None)
                {
                    builder.Append(" identity=").Append(column.Identity.ToString().ToLowerInvariant());
                }

                builder.Append('\n');

                if (column.Default != null)
                {
                    builder.Append("    default ").Append(Line(column.Default)).Append('\n');
                }

                if (column.GeneratedExpression != null)
                {
                    builder.Append("    generated ").Append(Line(column.GeneratedExpression)).Append('\n');
                }

                Comment(builder, "    ", column.Comment);
            }

            foreach (var constraint in relation.Constraints)
            {
                Constraint(builder, constraint);
            }

            foreach (var index in relation.Indexes)
            {
                Index(builder, index);
            }
        }

        private static void Constraint(StringBuilder builder, ConstraintDescription constraint)
        {
            builder.Append("  constraint ").Append(constraint.Kind switch
            {
                ConstraintKind.PrimaryKey => "primary key",
                ConstraintKind.Unique => "unique",
                ConstraintKind.ForeignKey => "foreign key",
                _ => "check"
            }).Append(' ').Append(Quote(constraint.Name));

            if (constraint.Kind == ConstraintKind.Check)
            {
                builder.Append(" (").Append(Line(constraint.Expression)).Append(')');
            }
            else
            {
                builder.Append(" (").Append(string.Join(", ", constraint.Columns.Select(Quote))).Append(')');
            }

            if (constraint.Kind == ConstraintKind.ForeignKey)
            {
                builder.Append(" references ").Append(Name(constraint.ReferencedSchema!, constraint.ReferencedTable!))
                    .Append(" (").Append(string.Join(", ", constraint.ReferencedColumns.Select(Quote))).Append(')')
                    .Append(" on delete ").Append(Action(constraint.OnDelete))
                    .Append(" on update ").Append(Action(constraint.OnUpdate));

                if (constraint.MatchFull)
                {
                    builder.Append(" match full");
                }
            }

            if (constraint.Deferrable)
            {
                builder.Append(constraint.InitiallyDeferred ? " deferrable initially deferred" : " deferrable");
            }

            if (!constraint.Validated)
            {
                builder.Append(" not valid");
            }

            builder.Append('\n');
        }

        private static void Index(StringBuilder builder, IndexDescription index)
        {
            builder.Append("  index ").Append(index.Unique ? "unique " : string.Empty).Append(index.Method).Append(' ')
                .Append(Quote(index.Name)).Append(" (");

            builder.Append(string.Join(", ", index.Keys.Select(Key)));

            builder.Append(')');

            if (index.Include.Length > 0)
            {
                builder.Append(" include (").Append(string.Join(", ", index.Include.Select(Quote))).Append(')');
            }

            if (index.Predicate != null)
            {
                builder.Append(" where (").Append(Line(index.Predicate)).Append(')');
            }

            if (index.NullsNotDistinct)
            {
                builder.Append(" nulls not distinct");
            }

            if (index.BackingConstraint != null)
            {
                builder.Append(" backs ").Append(Quote(index.BackingConstraint));
            }

            builder.Append('\n');

            Comment(builder, "    ", index.Comment);
        }

        private static string Key(IndexKeyDescription key)
        {
            var text = key.Column != null ? Quote(key.Column) : "(" + Line(key.Expression) + ")";

            if (key.Collation != null)
            {
                text += " collate " + key.Collation;
            }

            if (key.OperatorClass != null)
            {
                text += " " + key.OperatorClass;
            }

            if (key.Descending)
            {
                text += " desc";
            }

            if (key.Descending != key.NullsFirst)
            {
                text += key.NullsFirst ? " nulls first" : " nulls last";
            }

            return text;
        }

        private static void Diagnostics(StringBuilder builder, SchemaDescription description)
        {
            foreach (var block in description.PendingDoBlocks)
            {
                builder.Append("pending do ").Append(block.MigrationVersion).Append(' ').Append(block.MigrationName)
                    .Append(' ').Append(block.RecordedOrdinal).Append('.').Append(block.PositionInRecordedText)
                    .Append(' ').Append(block.BodyKind).Append(" [").Append(block.Features).Append("]\n");
            }

            foreach (var item in description.Unhandled)
            {
                builder.Append("unhandled ").Append(item.MigrationVersion).Append(' ').Append(item.MigrationName)
                    .Append(' ').Append(item.RecordedOrdinal).Append('.').Append(item.PositionInRecordedText)
                    .Append(' ').Append(item.Kind).Append(' ').Append(Line(item.Detail)).Append('\n');
            }

            foreach (var count in description.Counts)
            {
                builder.Append("count ").Append(count.Name).Append(' ').Append(count.Count).Append('\n');
            }
        }

        private static void Comment(StringBuilder builder, string indent, string? comment)
        {
            if (comment != null)
            {
                builder.Append(indent).Append("comment ").Append(Line(comment)).Append('\n');
            }
        }

        private static string Action(ForeignKeyAction action)
        {
            return action switch
            {
                ForeignKeyAction.Restrict => "restrict",
                ForeignKeyAction.Cascade => "cascade",
                ForeignKeyAction.SetNull => "set null",
                ForeignKeyAction.SetDefault => "set default",
                _ => "no action"
            };
        }

        private static string Name(string schema, string name)
        {
            return Quote(schema) + "." + Quote(name);
        }

        private static string Quote(string identifier)
        {
            return "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        }

        private static string Line(string? text)
        {
            return (text ?? string.Empty).Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
        }
    }
}
