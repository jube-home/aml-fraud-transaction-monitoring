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
using System.Text.RegularExpressions;
using Jube.Schema.Fold.Models;

namespace Jube.Schema.Fold.Handlers
{
    internal static class Dependents
    {
        private static readonly Regex unquoted = new("^[a-z_][a-z0-9_]*$", RegexOptions.Compiled,
            TimeSpan.FromSeconds(5));

        public static void DropForeignKeysReferencing(FoldState state, string schema, string table,
            Func<ConstraintDescription, bool> selector)
        {
            foreach (var relation in state.Relations.ToList())
            {
                var doomed = relation.Constraints
                    .Where(c => c.Kind == ConstraintKind.ForeignKey && c.ReferencedSchema == schema &&
                                c.ReferencedTable == table && selector(c))
                    .Select(c => c.Name).ToList();

                if (doomed.Count == 0)
                {
                    continue;
                }

                state.Put(relation with
                {
                    Constraints = [.. relation.Constraints.Where(c => !doomed.Contains(c.Name))]
                });
            }
        }

        public static RelationDescription DropColumn(FoldState state, RelationDescription relation, string column)
        {
            var doomedConstraints = relation.Constraints.Where(c => c.Columns.Contains(column))
                .Select(c => c.Name).ToList();

            var updated = relation with
            {
                Columns = [.. relation.Columns.Where(c => c.Name != column)],
                Constraints = [.. relation.Constraints.Where(c => !doomedConstraints.Contains(c.Name))],
                Indexes =
                [
                    .. relation.Indexes.Where(i => !i.ReferencedColumns.Contains(column) &&
                                                   (i.BackingConstraint == null ||
                                                    !doomedConstraints.Contains(i.BackingConstraint)))
                ]
            };

            DropForeignKeysReferencing(state, relation.Schema, relation.Name,
                c => c.ReferencedColumns.Contains(column));

            return updated;
        }

        public static RelationDescription RenameColumn(FoldState state, RelationDescription relation, string from,
            string to)
        {
            var pattern = $"\"{from}\"";
            var replacement = $"\"{to}\"";

            var updated = relation with
            {
                Columns =
                [
                    .. relation.Columns.Select(c => c.Name == from
                        ? c with { Name = to }
                        : c with { GeneratedExpression = Rewrite(c.GeneratedExpression) })
                ],
                Constraints =
                [
                    .. relation.Constraints.Select(c => c with
                    {
                        Columns = Names(c.Columns),
                        Expression = Rewrite(c.Expression)
                    })
                ],
                Indexes =
                [
                    .. relation.Indexes.Select(i => i with
                    {
                        Keys =
                        [
                            .. i.Keys.Select(k => k with
                            {
                                Column = k.Column == from ? to : k.Column,
                                Expression = Rewrite(k.Expression)
                            })
                        ],
                        Include = [.. i.Include.Select(n => n == from ? to : n)],
                        Predicate = Rewrite(i.Predicate),
                        ReferencedColumns = [.. Names(i.ReferencedColumns).Order(StringComparer.Ordinal)]
                    })
                ]
            };

            foreach (var other in state.Relations.ToList())
            {
                if (!other.Constraints.Any(c => c.Kind == ConstraintKind.ForeignKey &&
                                                c.ReferencedSchema == relation.Schema &&
                                                c.ReferencedTable == relation.Name))
                {
                    continue;
                }

                var changed = other with
                {
                    Constraints =
                    [
                        .. other.Constraints.Select(c => c.Kind == ConstraintKind.ForeignKey &&
                                                         c.ReferencedSchema == relation.Schema &&
                                                         c.ReferencedTable == relation.Name
                            ? c with { ReferencedColumns = [.. c.ReferencedColumns.Select(n => n == from ? to : n)] }
                            : c)
                    ]
                };

                if (other.Schema == updated.Schema && other.Name == updated.Name)
                {
                    updated = updated with { Constraints = changed.Constraints };
                }
                else
                {
                    state.Put(changed);
                }
            }

            return updated;

            string? Rewrite(string? text)
            {
                var quoted = text?.Replace(pattern, replacement, StringComparison.Ordinal);

                if (quoted == null || !unquoted.IsMatch(from))
                {
                    return quoted;
                }

                return Regex.Replace(quoted, $"""(?<![\w"'.]){Regex.Escape(from)}(?![\w"'(])""", to,
                    RegexOptions.None, TimeSpan.FromSeconds(5));
            }

            ImmutableArray<string> Names(ImmutableArray<string> names)
            {
                return [.. names.Select(n => n == from ? to : n).Distinct(StringComparer.Ordinal)];
            }
        }
    }
}
