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
    [Table(Name = "HAProxyServerStatus")]
    [MessagePackObject]
    [TableComment(
        "A sample of one HAProxy backend server: its status, health check result, current sessions and queue, and its response code counts.")]
    [PrimaryKeyConstraint("PK_HAProxyServerStatus")]
    [TableIndex("IX_HAProxyServerStatus_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_HAProxyServerStatus_PxName_Trgm", ["(lower(\"PxName\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_HAProxyServerStatus_Status_Trgm", ["(lower(\"Status\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_HAProxyServerStatus_SvName_Trgm", ["(lower(\"SvName\")) gin_trgm_ops"], Method = "gin")]
    public class HaProxyServerStatus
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
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(2)]
        public string PxName { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(3)]
        public string SvName { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(16)")]
        [Nullable]
        [Key(4)]
        public string Status { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(5)]
        public string Addr { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(6)]
        public string CheckStatus { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? CheckCode { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? ChkFail { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? ChkDown { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(10)]
        public int? LastChg { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? Scur { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? Qcur { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? Weight { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? Act { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [Key(15)]
        public int? Bck { get; set; }

        [Column(Order = 17)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(16)]
        public long? Hrsp2Xx { get; set; }

        [Column(Order = 18)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(17)]
        public long? Hrsp5Xx { get; set; }

        [Column(Order = 19)]
        [ColumnType("character varying(16)")]
        [Nullable]
        [Key(18)]
        public string Mode { get; set; }

        [Column(Order = 20)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(19)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 21)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(20)]
        public string Instance { get; set; }
    }
}