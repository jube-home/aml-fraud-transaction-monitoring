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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "Postgres backed store of recent request payloads keyed by model and entry, used where Redis is not the cache and read when a rule needs history for the same entity.")]
    [PrimaryKeyConstraint("PK_CachePayload")]
    [TableIndex("IX_CachePayload_EntityAnalysisModelId_CreatedDate", ["EntityAnalysisModelId", "CreatedDate DESC"])]
    [TableIndex("IX_CachePayload_EntityAnalysisModelInstanceEntryGuid", ["EntityAnalysisModelInstanceEntryGuid"],
        Unique = true)]
    public class CachePayload
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(1)]
        public long? EntityAnalysisModelId { get; set; }

        [Column(Order = 3)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(2)]
        public string Json { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(3)]
        public Guid? EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? ReferenceDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? UpdatedDate { get; set; }
    }
}