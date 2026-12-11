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
    public sealed record RelationDescription(
        string Schema,
        string Name,
        RelationKind Kind,
        ImmutableArray<ColumnDescription> Columns,
        ImmutableArray<ConstraintDescription> Constraints,
        ImmutableArray<IndexDescription> Indexes,
        string? Comment,
        string? PartitionOfSchema,
        string? PartitionOf,
        string? PartitionBound,
        string? PartitionKey,
        ImmutableArray<string> StorageOptions);
}
