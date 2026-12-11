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
using PgSqlParser;

namespace Jube.Schema.Fold.Describers
{
    internal static class ColumnDescriber
    {
        public static (ColumnDescription Column, IReadOnlyList<Constraint> Inline) Describe(ColumnDef definition,
            string table)
        {
            var notNull = definition.IsNotNull;
            string? defaultExpression = null;
            string? generated = null;
            var identity = IdentityKind.None;
            var inline = new List<Constraint>();

            var type = TypeNameRenderer.IsSerial(definition.TypeName, out var underlying)
                ? underlying
                : TypeNameRenderer.Render(definition.TypeName);

            if (TypeNameRenderer.IsSerial(definition.TypeName, out _))
            {
                notNull = true;
                defaultExpression = $"nextval('{table}_{definition.Colname}_seq'::regclass)";
            }

            foreach (var constraint in definition.Constraints.Select(c => c.Constraint))
            {
                switch (constraint.Contype)
                {
                    case ConstrType.ConstrNotnull:
                        notNull = true;

                        break;
                    case ConstrType.ConstrDefault:
                        defaultExpression = ExpressionText.Render(constraint.RawExpr);

                        break;
                    case ConstrType.ConstrIdentity:
                        identity = constraint.GeneratedWhen == "a" ? IdentityKind.Always : IdentityKind.ByDefault;
                        notNull = true;

                        break;
                    case ConstrType.ConstrGenerated:
                        generated = ExpressionText.Render(constraint.RawExpr);

                        break;
                    case ConstrType.ConstrPrimary:
                        notNull = true;
                        inline.Add(constraint);

                        break;
                    case ConstrType.ConstrUnique or ConstrType.ConstrForeign or ConstrType.ConstrCheck:
                        inline.Add(constraint);

                        break;
                }
            }

            return (new ColumnDescription(definition.Colname, type, notNull, defaultExpression, identity, generated,
                null), inline);
        }
    }
}
