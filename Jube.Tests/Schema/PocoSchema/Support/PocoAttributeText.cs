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

using System.Collections.Generic;
using System.Linq;
using System.Text;
using Jube.Data.Schema;
using Jube.Schema.Fold.Models;
using Jube.Schema.Poco;

namespace Jube.Test.Schema.PocoSchema.Support
{
    public static class PocoAttributeText
    {
        public static string Literal(string value)
        {
            var text = new StringBuilder("\"");

            foreach (var character in value)
            {
                switch (character)
                {
                    case '\\':
                        text.Append("\\\\");

                        break;
                    case '"':
                        text.Append("\\\"");

                        break;
                    case '\n':
                        text.Append("\\n");

                        break;
                    case '\r':
                        text.Append("\\r");

                        break;
                    case '\t':
                        text.Append("\\t");

                        break;
                    default:
                        if (char.IsControl(character))
                        {
                            text.Append("\\u").Append(((int)character).ToString("x4"));
                        }
                        else
                        {
                            text.Append(character);
                        }

                        break;
                }
            }

            return text.Append('"').ToString();
        }

        public static string Literals(IEnumerable<string> values)
        {
            return "[" + string.Join(", ", values.Select(Literal)) + "]";
        }

        public static string TableComment(RelationDescription relation)
        {
            return $"[TableComment({Literal(relation.Comment!)})]";
        }

        public static string PartitionedBy(RelationDescription relation)
        {
            return $"[TablePartitionedBy({Literal(relation.PartitionKey!)})]";
        }

        public static string Storage(RelationDescription relation)
        {
            return $"[TableStorage({string.Join(", ", relation.StorageOptions.Select(Literal))})]";
        }

        public static string Constraint(RelationDescription relation, ConstraintDescription constraint)
        {
            var backing = relation.Indexes.SingleOrDefault(i => i.BackingConstraint == constraint.Name);
            var named = new List<string>();

            if (constraint.Kind == ConstraintKind.ForeignKey)
            {
                if (!string.IsNullOrEmpty(constraint.ReferencedSchema) && constraint.ReferencedSchema != "public")
                {
                    named.Add($"ReferencedSchema = {Literal(constraint.ReferencedSchema)}");
                }

                if (constraint.OnDelete != ForeignKeyAction.NoAction)
                {
                    named.Add($"OnDelete = {Action(constraint.OnDelete)}");
                }

                if (constraint.OnUpdate != ForeignKeyAction.NoAction)
                {
                    named.Add($"OnUpdate = {Action(constraint.OnUpdate)}");
                }

                if (constraint.MatchFull)
                {
                    named.Add("MatchFull = true");
                }
            }

            if (constraint.Deferrable)
            {
                named.Add("Deferrable = true");
            }

            if (constraint.InitiallyDeferred)
            {
                named.Add("InitiallyDeferred = true");
            }

            // ReSharper disable once ConvertIfStatementToSwitchStatement
            if (constraint.Kind is ConstraintKind.ForeignKey or ConstraintKind.Check && !constraint.Validated)
            {
                named.Add("NotValid = true");
            }

            if (constraint.Kind is ConstraintKind.PrimaryKey or ConstraintKind.Unique &&
                backing is { Include.Length: > 0 })
            {
                named.Add($"Include = {Literals(backing.Include)}");
            }

            var tail = named.Count == 0 ? string.Empty : ", " + string.Join(", ", named);

            return constraint.Kind switch
            {
                ConstraintKind.PrimaryKey => $"[PrimaryKeyConstraint({Literal(constraint.Name)}{tail})]",
                ConstraintKind.Unique =>
                    $"[UniqueConstraint({Literal(constraint.Name)}, {Literals(constraint.Columns)}{tail})]",
                ConstraintKind.ForeignKey =>
                    $"[ForeignKeyConstraint({Literal(constraint.Name)}, {Literals(constraint.Columns)}, {Literal(constraint.ReferencedTable!)}, {Literals(constraint.ReferencedColumns)}{tail})]",
                _ => $"[CheckConstraint({Literal(constraint.Name)}, {Literal(constraint.Expression!)}{tail})]"
            };
        }

        public static string Partition(RelationDescription partition)
        {
            var named = new List<string>();

            if (partition.Comment != null)
            {
                named.Add($"Comment = {Literal(partition.Comment)}");
            }

            if (partition.StorageOptions.Length > 0)
            {
                named.Add($"Storage = {Literals(partition.StorageOptions)}");
            }

            var tail = named.Count == 0 ? string.Empty : ", " + string.Join(", ", named);

            return $"[TablePartition({Literal(partition.Name)}, {Literal(partition.PartitionBound!)}{tail})]";
        }

        public static string Index(IndexDescription index, string? partition = null)
        {
            var named = new List<string>();

            if (index.Unique)
            {
                named.Add("Unique = true");
            }

            if (index.Method != "btree")
            {
                named.Add($"Method = {Literal(index.Method)}");
            }

            if (index.Include.Length > 0)
            {
                named.Add($"Include = {Literals(index.Include)}");
            }

            if (index.Predicate != null)
            {
                named.Add($"Predicate = {Literal(index.Predicate)}");
            }

            if (index.NullsNotDistinct)
            {
                named.Add("NullsNotDistinct = true");
            }

            if (index.Comment != null)
            {
                named.Add($"Comment = {Literal(index.Comment)}");
            }

            if (partition != null)
            {
                named.Add($"Partition = {Literal(partition)}");
            }

            var tail = named.Count == 0 ? string.Empty : ", " + string.Join(", ", named);

            return $"[TableIndex({Literal(index.Name)}, {Literals(index.Keys.Select(PocoIndexKeyText.Format))}{tail})]";
        }

        public static IEnumerable<string> Column(RelationDescription relation, ColumnDescription column, int order)
        {
            var key = relation.Constraints.FirstOrDefault(c => c.Kind == ConstraintKind.PrimaryKey)?.Columns
                .IndexOf(column.Name) ?? -1;

            var composite =
                (relation.Constraints.FirstOrDefault(c => c.Kind == ConstraintKind.PrimaryKey)?.Columns.Length ?? 0) >
                1;

            yield return $"[Column(Order = {order})]";
            yield return ColumnType(column);
            yield return Nullability(column);

            if (key >= 0)
            {
                yield return composite ? $"[PrimaryKey({key})]" : "[PrimaryKey]";
            }

            if (column.Identity != IdentityKind.None)
            {
                yield return "[Identity]";
                yield return ColumnIdentity(column);
            }

            if (column.Default != null)
            {
                yield return ColumnDefault(column);
            }

            if (column.GeneratedExpression != null)
            {
                yield return ColumnGenerated(column);
            }

            if (column.Comment != null)
            {
                yield return ColumnComment(column);
            }
        }

        public static string ColumnType(ColumnDescription column)
        {
            return $"[ColumnType({Literal(column.Type)})]";
        }

        public static string Nullability(ColumnDescription column)
        {
            return column.NotNull ? "[NotNull]" : "[Nullable]";
        }

        public static string ColumnIdentity(ColumnDescription column)
        {
            return
                $"[ColumnIdentity(IdentityGeneration.{(column.Identity == IdentityKind.Always ? nameof(IdentityGeneration.Always) : nameof(IdentityGeneration.ByDefault))})]";
        }

        public static string ColumnDefault(ColumnDescription column)
        {
            return $"[ColumnDefault({Literal(column.Default!)})]";
        }

        public static string ColumnGenerated(ColumnDescription column)
        {
            return $"[ColumnGenerated({Literal(column.GeneratedExpression!)})]";
        }

        public static string ColumnComment(ColumnDescription column)
        {
            return $"[ColumnComment({Literal(column.Comment!)})]";
        }

        private static string Action(ForeignKeyAction action)
        {
            return "ReferentialAction." + action switch
            {
                ForeignKeyAction.Restrict => nameof(ReferentialAction.Restrict),
                ForeignKeyAction.Cascade => nameof(ReferentialAction.Cascade),
                ForeignKeyAction.SetNull => nameof(ReferentialAction.SetNull),
                ForeignKeyAction.SetDefault => nameof(ReferentialAction.SetDefault),
                _ => nameof(ReferentialAction.NoAction)
            };
        }
    }
}