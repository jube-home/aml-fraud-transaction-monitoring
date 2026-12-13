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
    internal static class ConstraintDescriber
    {
        public static (ConstraintDescription? Constraint, ImmutableArray<string> Include, string? Unsupported) Describe(
            Constraint constraint, string relation, IReadOnlyList<string> contextColumns,
            Func<string, bool> indexNameInUse, Func<string, bool> constraintNameInUse)
        {
            if (constraint.Indexname != string.Empty || constraint.Options.Count > 0 ||
                constraint.AccessMethod != string.Empty)
            {
                return (null, [], "constraint with USING INDEX, WITH options or an access method");
            }

            var keys = constraint.Keys.Count > 0
                ? constraint.Keys.Select(k => k.String.Sval).ToList()
                : contextColumns.ToList();

            var include = constraint.Including.Select(k => k.String.Sval).ToImmutableArray();

            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (constraint.Contype)
            {
                case ConstrType.ConstrPrimary:
                {
                    var name = constraint.Conname != string.Empty
                        ? constraint.Conname
                        : ObjectNaming.Choose(relation, null, "pkey", indexNameInUse);

                    return (Key(name, ConstraintKind.PrimaryKey, keys, constraint), include, null);
                }
                case ConstrType.ConstrUnique:
                {
                    var name = constraint.Conname != string.Empty
                        ? constraint.Conname
                        : ObjectNaming.Choose(relation, ObjectNaming.ColumnAddition(keys), "key", indexNameInUse);

                    return (Key(name, ConstraintKind.Unique, keys, constraint), include, null);
                }
                case ConstrType.ConstrForeign:
                    return (Foreign(constraint, relation, contextColumns, constraintNameInUse), [], null);
                case ConstrType.ConstrCheck:
                    return (Check(constraint, relation, constraintNameInUse), [], null);
                default:
                    return (null, [], constraint.Contype.ToString());
            }
        }

        private static ConstraintDescription Key(string name, ConstraintKind kind, IReadOnlyList<string> keys,
            Constraint constraint)
        {
            return new ConstraintDescription(name, kind, [.. keys], null, null, [], ForeignKeyAction.NoAction,
                ForeignKeyAction.NoAction, false, constraint.Deferrable, constraint.Initdeferred, null, true);
        }

        private static ConstraintDescription Foreign(Constraint constraint, string relation,
            IReadOnlyList<string> contextColumns, Func<string, bool> constraintNameInUse)
        {
            var columns = constraint.FkAttrs.Count > 0
                ? constraint.FkAttrs.Select(k => k.String.Sval).ToList()
                : contextColumns.ToList();

            var (schema, table) = QualifiedNames.FromRangeVar(constraint.Pktable);

            var name = constraint.Conname != string.Empty
                ? constraint.Conname
                : ObjectNaming.Choose(relation, columns.FirstOrDefault(), "fkey", constraintNameInUse);

            return new ConstraintDescription(name, ConstraintKind.ForeignKey, [.. columns],
                QualifiedNames.Resolve(schema), table, [.. constraint.PkAttrs.Select(k => k.String.Sval)],
                Action(constraint.FkDelAction), Action(constraint.FkUpdAction), constraint.FkMatchtype == "f",
                constraint.Deferrable, constraint.Initdeferred, null, !constraint.SkipValidation);
        }

        private static ConstraintDescription Check(Constraint constraint, string relation,
            Func<string, bool> constraintNameInUse)
        {
            var references = ExpressionReferences.Columns(constraint.RawExpr);

            var name = constraint.Conname != string.Empty
                ? constraint.Conname
                : ObjectNaming.Choose(relation, references.Count == 1 ? references[0] : null, "check",
                    constraintNameInUse);

            return new ConstraintDescription(name, ConstraintKind.Check, [.. references], null, null, [],
                ForeignKeyAction.NoAction, ForeignKeyAction.NoAction, false, constraint.Deferrable,
                constraint.Initdeferred, ExpressionText.Render(constraint.RawExpr), !constraint.SkipValidation);
        }

        private static ForeignKeyAction Action(string code)
        {
            return code switch
            {
                "r" => ForeignKeyAction.Restrict,
                "c" => ForeignKeyAction.Cascade,
                "n" => ForeignKeyAction.SetNull,
                "d" => ForeignKeyAction.SetDefault,
                _ => ForeignKeyAction.NoAction
            };
        }
    }
}
