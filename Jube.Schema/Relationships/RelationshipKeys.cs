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

namespace Jube.Schema.Relationships
{
    public static class RelationshipKeys
    {
        private static readonly HashSet<string> integerTypes = new(StringComparer.Ordinal)
            { "smallint", "integer", "bigint" };

        public static bool IsInteger(string type)
        {
            return integerTypes.Contains(type);
        }

        public static bool IsUnique(RelationDescription relation, ImmutableArray<string> columns)
        {
            var wanted = columns.OrderBy(c => c, StringComparer.Ordinal).ToList();

            return relation.Constraints.Where(c => c.Kind is ConstraintKind.PrimaryKey or ConstraintKind.Unique)
                       .Any(c => c.Columns.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(wanted)) ||
                   relation.Indexes.Where(i =>
                           i is { Unique: true, Predicate: null } && i.Keys.All(k => k.Column != null))
                       .Any(i => i.Keys.Select(k => k.Column!).OrderBy(x => x, StringComparer.Ordinal)
                           .SequenceEqual(wanted));
        }

        public static bool AnyNullable(RelationDescription relation, ImmutableArray<string> columns)
        {
            return columns.Any(name => relation.Columns.Any(c => c.Name == name && !c.NotNull) ||
                                       relation.Columns.All(c => c.Name != name));
        }

        public static ImmutableArray<string> PrimaryKey(RelationDescription relation)
        {
            return [.. relation.Constraints.Where(c => c.Kind == ConstraintKind.PrimaryKey).SelectMany(c => c.Columns)];
        }
    }
}