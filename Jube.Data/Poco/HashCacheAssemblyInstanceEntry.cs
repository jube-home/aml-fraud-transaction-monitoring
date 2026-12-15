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

using System;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "One compiled assembly in the cache, keyed by the hash of the script that produced it, holding both the source and the compiled binary so a restart need not recompile.")]
    [PrimaryKeyConstraint("PK_HashCacheAssemblyInstanceEntry")]
    [ForeignKeyConstraint("FK_HashCacheAssemblyInstanceEntry_HashCacheAssemblyInstanceId_H",
        ["HashCacheAssemblyInstanceId"], "HashCacheAssemblyInstance", ["Id"])]
    [TableIndex("IX_HashCacheAssemblyInstanceEntry_HashCacheAssemblyInstanceId", ["HashCacheAssemblyInstanceId"])]
    [TableIndex("IX_HashCacheAssemblyInstanceEntry_ScriptHash", ["ScriptHash"], Unique = true)]
    public class HashCacheAssemblyInstanceEntry
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [Nullable]
        [Key(1)]
        public long? HashCacheAssemblyInstanceId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string ScriptHash { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(3)]
        public long? Bytes { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string Code { get; set; }

        [Column(Order = 6)]
        [ColumnType("bytea")]
        [Nullable]
        [Key(5)]
        public byte[] Binary { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? LastSeenDate { get; set; }
    }
}