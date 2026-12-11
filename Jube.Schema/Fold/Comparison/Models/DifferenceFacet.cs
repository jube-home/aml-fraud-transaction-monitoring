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

namespace Jube.Schema.Fold.Comparison.Models
{
    public enum DifferenceFacet
    {
        Schema = 1,
        Extension = 2,
        Relation = 3,
        RelationKind = 4,
        PartitionParent = 5,
        PartitionBound = 6,
        PartitionKey = 7,
        StorageOptions = 8,
        RelationComment = 9,
        Column = 10,
        ColumnOrder = 11,
        ColumnType = 12,
        ColumnNullability = 13,
        ColumnDefault = 14,
        ColumnIdentity = 15,
        ColumnGenerated = 16,
        ColumnComment = 17,
        Constraint = 18,
        ConstraintDefinition = 19,
        Index = 20,
        IndexDefinition = 21,
        IndexComment = 22
    }
}
