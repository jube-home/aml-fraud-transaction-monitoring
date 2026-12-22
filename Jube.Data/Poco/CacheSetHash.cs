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

using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "Postgres backed hash and set storage standing in for Redis, partitioned across the CacheSetHash_0 to CacheSetHash_3 tables by key. Values are held in whichever of the typed columns matches, and the meaning of a key belongs to whatever wrote it rather than to this table.")]
    [TablePartitionedBy("HASH (\"Key\")")]
    [TablePartition("CacheSetHash_0", "FOR VALUES WITH (MODULUS 4, REMAINDER 0)",
        Comment = "One partition of CacheSetHash, selected by a hash of the key. See CacheSetHash.",
        Storage =
        [
            "fillfactor=70", "autovacuum_vacuum_scale_factor=0.005", "autovacuum_vacuum_threshold=50",
            "autovacuum_vacuum_cost_delay=0", "autovacuum_vacuum_cost_limit=400",
            "autovacuum_analyze_scale_factor=0.005", "parallel_workers=4"
        ])]
    [TablePartition("CacheSetHash_1", "FOR VALUES WITH (MODULUS 4, REMAINDER 1)",
        Comment = "One partition of CacheSetHash, selected by a hash of the key. See CacheSetHash.",
        Storage =
        [
            "fillfactor=70", "autovacuum_vacuum_scale_factor=0.005", "autovacuum_vacuum_threshold=50",
            "autovacuum_vacuum_cost_delay=0", "autovacuum_vacuum_cost_limit=400",
            "autovacuum_analyze_scale_factor=0.005", "parallel_workers=4"
        ])]
    [TablePartition("CacheSetHash_2", "FOR VALUES WITH (MODULUS 4, REMAINDER 2)",
        Comment = "One partition of CacheSetHash, selected by a hash of the key. See CacheSetHash.",
        Storage =
        [
            "fillfactor=70", "autovacuum_vacuum_scale_factor=0.005", "autovacuum_vacuum_threshold=50",
            "autovacuum_vacuum_cost_delay=0", "autovacuum_vacuum_cost_limit=400",
            "autovacuum_analyze_scale_factor=0.005", "parallel_workers=4"
        ])]
    [TablePartition("CacheSetHash_3", "FOR VALUES WITH (MODULUS 4, REMAINDER 3)",
        Comment = "One partition of CacheSetHash, selected by a hash of the key. See CacheSetHash.",
        Storage =
        [
            "fillfactor=70", "autovacuum_vacuum_scale_factor=0.005", "autovacuum_vacuum_threshold=50",
            "autovacuum_vacuum_cost_delay=0", "autovacuum_vacuum_cost_limit=400",
            "autovacuum_analyze_scale_factor=0.005", "parallel_workers=4"
        ])]
    [PrimaryKeyConstraint("PK_CacheSetHash")]
    [TableIndex("IX_CacheSetHash_Deleted", ["Key", "Field"], Predicate = "\"Deleted\" = 1")]
    [TableIndex("CacheSetHash_0_Key_Field_idx", ["Key", "Field"], Include = ["ByteValue", "IntValue", "FloatValue"],
        Partition = "CacheSetHash_0")]
    [TableIndex("CacheSetHash_0_Key_Field_idx1", ["Key", "Field"],
        Include = ["ByteValue", "IntValue", "FloatValue", "Deleted"], Partition = "CacheSetHash_0")]
    [TableIndex("CacheSetHash_1_Key_Field_idx", ["Key", "Field"], Include = ["ByteValue", "IntValue", "FloatValue"],
        Partition = "CacheSetHash_1")]
    [TableIndex("CacheSetHash_1_Key_Field_idx1", ["Key", "Field"],
        Include = ["ByteValue", "IntValue", "FloatValue", "Deleted"], Partition = "CacheSetHash_1")]
    [TableIndex("CacheSetHash_2_Key_Field_idx", ["Key", "Field"], Include = ["ByteValue", "IntValue", "FloatValue"],
        Partition = "CacheSetHash_2")]
    [TableIndex("CacheSetHash_2_Key_Field_idx1", ["Key", "Field"],
        Include = ["ByteValue", "IntValue", "FloatValue", "Deleted"], Partition = "CacheSetHash_2")]
    [TableIndex("CacheSetHash_3_Key_Field_idx", ["Key", "Field"], Include = ["ByteValue", "IntValue", "FloatValue"],
        Partition = "CacheSetHash_3")]
    [TableIndex("CacheSetHash_3_Key_Field_idx1", ["Key", "Field"],
        Include = ["ByteValue", "IntValue", "FloatValue", "Deleted"], Partition = "CacheSetHash_3")]
    public class CacheSetHash
    {
        [Column(Order = 1)]
        [ColumnType("text")]
        [NotNull]
        [PrimaryKey(0)]
        [Key(0)]
        public string Key { get; set; }

        [Column(Order = 2)]
        [ColumnType("text")]
        [NotNull]
        [PrimaryKey(1)]
        [Key(1)]
        public string Field { get; set; }

        [Column(Order = 3)]
        [ColumnType("bytea")]
        [Nullable]
        [Key(2)]
        public byte[] ByteValue { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(3)]
        public long? IntValue { get; set; }

        [Column(Order = 5)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(4)]
        public double? FloatValue { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the field is in use, 1 once it has been logically deleted, which empties its values. The application database role has no DELETE grant, so a hash field is never removed physically by the application: setting the field again revives the row, and every read filters on Deleted = 0. The retention purge removes the rows with Deleted = 1 physically under the purge role, using the partial index IX_CacheSetHash_Deleted to find them.")]
        [Key(5)]
        public short Deleted { get; set; }
    }
}