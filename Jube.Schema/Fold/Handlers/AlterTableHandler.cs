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
    internal static class AlterTableHandler
    {
        public static FoldOutcome Apply(FoldState state, FoldContext context, AlterTableStmt alter)
        {
            var (declaredSchema, name) = QualifiedNames.FromRangeVar(alter.Relation);

            if (alter.Objtype != ObjectType.ObjectTable)
            {
                return state.Unhandled(context, UnhandledKind.UnsupportedStatement, "ALTER " + alter.Objtype);
            }

            if (state.IsTemporary(declaredSchema, name))
            {
                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.TemporaryObject);

                return FoldOutcome.NoSchemaEffect;
            }

            var schema = QualifiedNames.Resolve(declaredSchema);

            if (state.Find(schema, name) == null)
            {
                if (!alter.MissingOk)
                {
                    return state.Unhandled(context, UnhandledKind.UnknownRelation, $"{schema}.{name}");
                }

                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            var worst = FoldOutcome.NoSchemaEffect;

            foreach (var command in alter.Cmds.Select(c => c.AlterTableCmd))
            {
                var outcome = Command(state, context, schema, name, command);

                if (outcome > worst)
                {
                    worst = outcome;
                }
            }

            return worst;
        }

        private static FoldOutcome Command(FoldState state, FoldContext context, string schema, string table,
            AlterTableCmd command)
        {
            var relation = state.Find(schema, table)!;

            return command.Subtype switch
            {
                AlterTableType.AtAddColumn => AddColumn(state, context, relation, command),
                AlterTableType.AtDropColumn => WithColumn(state, context, relation, command.Name, command.MissingOk,
                    _ => { state.Put(Dependents.DropColumn(state, relation, command.Name)); }),
                AlterTableType.AtAlterColumnType => WithColumn(state, context, relation, command.Name, false,
                    column =>
                    {
                        Replace(state, relation,
                            column with { Type = TypeNameRenderer.Render(command.Def.ColumnDef.TypeName) });
                    }),
                AlterTableType.AtColumnDefault => WithColumn(state, context, relation, command.Name, false, column =>
                {
                    Replace(state, relation, column with
                    {
                        Default = command.Def == null ? null : ExpressionText.Render(command.Def)
                    });
                }),
                AlterTableType.AtSetNotNull => WithColumn(state, context, relation, command.Name, false,
                    column => Replace(state, relation, column with { NotNull = true })),
                AlterTableType.AtDropNotNull => WithColumn(state, context, relation, command.Name, false,
                    column => Replace(state, relation, column with { NotNull = false })),
                AlterTableType.AtAddIdentity => WithColumn(state, context, relation, command.Name, false, column =>
                {
                    Replace(state, relation, column with
                    {
                        Identity = command.Def.Constraint.GeneratedWhen == "a"
                            ? IdentityKind.Always
                            : IdentityKind.ByDefault,
                        NotNull = true
                    });
                }),
                AlterTableType.AtDropIdentity => WithColumn(state, context, relation, command.Name, command.MissingOk,
                    column => Replace(state, relation, column with { Identity = IdentityKind.None })),
                AlterTableType.AtSetIdentity => WithColumn(state, context, relation, command.Name, false,
                    column => Replace(state, relation, SetIdentity(column, command))),
                AlterTableType.AtAddConstraint => AddConstraint(state, context, relation, command),
                AlterTableType.AtDropConstraint => DropConstraint(state, context, relation, command),
                AlterTableType.AtValidateConstraint => ValidateConstraint(state, context, relation, command),
                _ => state.Unhandled(context, UnhandledKind.UnsupportedAlterCommand,
                    command.Subtype.ToString())
            };
        }

        private static FoldOutcome AddColumn(FoldState state, FoldContext context, RelationDescription relation,
            AlterTableCmd command)
        {
            var (column, inline) = ColumnDescriber.Describe(command.Def.ColumnDef, relation.Name);

            if (relation.Columns.Any(c => c.Name == column.Name))
            {
                if (!command.MissingOk)
                {
                    return state.Unhandled(context, UnhandledKind.ObjectAlreadyExists,
                        $"column {relation.Name}.{column.Name}");
                }

                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            var updated = relation with { Columns = relation.Columns.Add(column) };

            foreach (var constraint in inline)
            {
                var (next, failure) = ConstraintApplier.Add(state, context, updated, constraint, [column.Name]);

                if (failure != null)
                {
                    return failure.Value;
                }

                updated = next;
            }

            state.Put(updated);

            return FoldOutcome.Applied;
        }

        private static FoldOutcome AddConstraint(FoldState state, FoldContext context, RelationDescription relation,
            AlterTableCmd command)
        {
            var (updated, failure) = ConstraintApplier.Add(state, context, relation, command.Def.Constraint, []);

            if (failure != null)
            {
                return failure.Value;
            }

            state.Put(updated);

            return FoldOutcome.Applied;
        }

        private static FoldOutcome DropConstraint(FoldState state, FoldContext context, RelationDescription relation,
            AlterTableCmd command)
        {
            if (relation.Constraints.All(c => c.Name != command.Name))
            {
                if (!command.MissingOk)
                {
                    return state.Unhandled(context, UnhandledKind.UnknownConstraint, $"{relation.Name}.{command.Name}");
                }

                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            state.Put(ConstraintApplier.Remove(relation, command.Name));

            return FoldOutcome.Applied;
        }

        private static FoldOutcome ValidateConstraint(FoldState state, FoldContext context,
            RelationDescription relation, AlterTableCmd command)
        {
            if (relation.Constraints.All(c => c.Name != command.Name))
            {
                return state.Unhandled(context, UnhandledKind.UnknownConstraint, $"{relation.Name}.{command.Name}");
            }

            state.Put(relation with
            {
                Constraints =
                [
                    .. relation.Constraints.Select(c => c.Name == command.Name ? c with { Validated = true } : c)
                ]
            });

            return FoldOutcome.Applied;
        }

        private static FoldOutcome WithColumn(FoldState state, FoldContext context, RelationDescription relation,
            string columnName, bool missingOk, Action<ColumnDescription> change)
        {
            var column = relation.Columns.FirstOrDefault(c => c.Name == columnName);

            if (column == null)
            {
                if (!missingOk)
                {
                    return state.Unhandled(context, UnhandledKind.UnknownColumn, $"{relation.Name}.{columnName}");
                }

                state.Count("NoSchemaEffect:" + NoSchemaEffectReason.AlreadySatisfied);

                return FoldOutcome.NoSchemaEffect;
            }

            change(column);

            return FoldOutcome.Applied;
        }

        private static void Replace(FoldState state, RelationDescription relation, ColumnDescription column)
        {
            var current = state.Find(relation.Schema, relation.Name)!;

            state.Put(current with
            {
                Columns = [.. current.Columns.Select(c => c.Name == column.Name ? column : c)]
            });
        }

        private static ColumnDescription SetIdentity(ColumnDescription column, AlterTableCmd command)
        {
            foreach (var option in command.Def.List.Items.Select(i => i.DefElem))
            {
                if (option.Defname == "generated")
                {
                    return column with
                    {
                        Identity = option.Arg.Integer.Ival == 'a' ? IdentityKind.Always : IdentityKind.ByDefault
                    };
                }
            }

            return column;
        }
    }
}