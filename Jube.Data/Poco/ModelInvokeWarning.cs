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
        "One row per invocation that ran slower than its warning threshold, with the elapsed time, the gap since the previous entry and the thread it ran on. Written only on breach.")]
    [PrimaryKeyConstraint("PK_ModelInvokeWarning")]
    [TableIndex("IX_ModelInvokeWarning_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_ModelInvokeWarning_EntityAnalysisModelGuid", ["EntityAnalysisModelGuid"])]
    [TableIndex("IX_ModelInvokeWarning_EntityAnalysisModelName_Trgm",
        ["(lower(\"EntityAnalysisModelName\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_ModelInvokeWarning_Message_Trgm", ["(lower(\"Message\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_ModelInvokeWarning_OccurredDate", ["OccurredDate"])]
    public class ModelInvokeWarning
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(1)]
        public DateTime? OccurredDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(2)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(3)]
        public string EntityAnalysisModelName { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(4)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string Message { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? ElapsedMicroseconds { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long? SinceLastEntryMicroseconds { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? ThreadId { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(10)]
        public string Instance { get; set; }
    }
}