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

namespace Jube.Schema.Fold.Models
{
    public sealed record ConstraintDescription(
        string Name,
        ConstraintKind Kind,
        ImmutableArray<string> Columns,
        string? ReferencedSchema,
        string? ReferencedTable,
        ImmutableArray<string> ReferencedColumns,
        ForeignKeyAction OnDelete,
        ForeignKeyAction OnUpdate,
        bool MatchFull,
        bool Deferrable,
        bool InitiallyDeferred,
        string? Expression,
        bool Validated);
}
