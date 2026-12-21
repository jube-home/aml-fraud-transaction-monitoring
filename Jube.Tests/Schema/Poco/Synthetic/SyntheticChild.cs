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

using LinqToDB.Mapping;

namespace Jube.Test.Schema.Poco.Synthetic
{
    [Table(Name = "SyntheticChildTable")]
    public class SyntheticChild
    {
        [Column] [PrimaryKey(0)] public int ParentId { get; set; }
        [Column("Renamed")] [PrimaryKey(1)] public int Other { get; set; }

        [Association(ThisKey = "ParentId", OtherKey = "Id", CanBeNull = false)]
        public SyntheticParent Parent { get; set; } = null!;

        [Association(ThisKey = "ParentId", OtherKey = "Id", CanBeNull = true)]
        [Column]
        public SyntheticParent? AlsoAColumn { get; set; }
    }
}