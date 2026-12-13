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
    public static class ConstraintSqlRenderer
    {
        public static string Definition(RelationDescription relation, ConstraintDescription constraint)
        {
            var text = $"CONSTRAINT {SqlSyntax.Identifier(constraint.Name)} ";

            switch (constraint.Kind)
            {
                case ConstraintKind.PrimaryKey:
                case ConstraintKind.Unique:
                    text += constraint.Kind == ConstraintKind.PrimaryKey ? "PRIMARY KEY" : "UNIQUE";

                    var backing = relation.Indexes.FirstOrDefault(i => i.BackingConstraint == constraint.Name);

                    if (backing is { NullsNotDistinct: true } && constraint.Kind == ConstraintKind.Unique)
                    {
                        text += " NULLS NOT DISTINCT";
                    }

                    text += $" ({SqlSyntax.IdentifierList(constraint.Columns)})";

                    if (backing is { Include.Length: > 0 })
                    {
                        text += $" INCLUDE ({SqlSyntax.IdentifierList(backing.Include)})";
                    }

                    break;
                case ConstraintKind.ForeignKey:
                    text += $"FOREIGN KEY ({SqlSyntax.IdentifierList(constraint.Columns)}) REFERENCES " +
                            SqlSyntax.Relation(constraint.ReferencedSchema ?? "public", constraint.ReferencedTable!);

                    if (constraint.ReferencedColumns.Length > 0)
                    {
                        text += $" ({SqlSyntax.IdentifierList(constraint.ReferencedColumns)})";
                    }

                    if (constraint.MatchFull)
                    {
                        text += " MATCH FULL";
                    }

                    if (constraint.OnDelete != ForeignKeyAction.NoAction)
                    {
                        text += " ON DELETE " + Action(constraint.OnDelete);
                    }

                    if (constraint.OnUpdate != ForeignKeyAction.NoAction)
                    {
                        text += " ON UPDATE " + Action(constraint.OnUpdate);
                    }

                    break;
                case ConstraintKind.Check:
                default:
                    text += $"CHECK ({constraint.Expression})";

                    break;
            }

            if (constraint.Deferrable)
            {
                text += constraint.InitiallyDeferred ? " DEFERRABLE INITIALLY DEFERRED" : " DEFERRABLE";
            }

            return text;
        }

        private static string Action(ForeignKeyAction action)
        {
            return action switch
            {
                ForeignKeyAction.Restrict => "RESTRICT",
                ForeignKeyAction.Cascade => "CASCADE",
                ForeignKeyAction.SetNull => "SET NULL",
                ForeignKeyAction.SetDefault => "SET DEFAULT",
                _ => "NO ACTION"
            };
        }
    }
}