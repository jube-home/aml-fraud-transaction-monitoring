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

#nullable disable

using Jube.Data.Schema;
using LinqToDB.Mapping;

namespace Jube.Test.Schema.PocoSchema.Fixtures
{
    [Table]
    [TablePartitionedBy("HASH (\"Key\")")]
    [TablePartition("RtPartitioned_0", "FOR VALUES WITH (MODULUS 2, REMAINDER 0)", Comment = "The first half.",
        Storage = ["fillfactor=70"])]
    [TablePartition("RtPartitioned_1", "FOR VALUES WITH (MODULUS 2, REMAINDER 1)")]
    [TableIndex("RtPartitioned_0_Key_idx", ["Key"], Include = ["Value"], Partition = "RtPartitioned_0")]
    [PrimaryKeyConstraint("PK_RtPartitioned")]
    public class RtPartitioned
    {
        [Column(Order = 1)]
        [ColumnType("text")]
        [PrimaryKey(1)]
        public string Key { get; set; }

        [Column(Order = 2)]
        [ColumnType("text")]
        [PrimaryKey(2)]
        public string Field { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        public string Value { get; set; }
    }
}