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
        "Connection level Redis events, such as a failure or a restoration, with the endpoint, the retry count and backoff, and how many transactions were affected.")]
    [PrimaryKeyConstraint("PK_RespConnectionEvent")]
    [TableIndex("IX_RespConnectionEvent_ConnectionTypeId", ["ConnectionTypeId"])]
    [TableIndex("IX_RespConnectionEvent_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_RespConnectionEvent_EndPoint_Trgm", ["(lower(\"EndPoint\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespConnectionEvent_EventTypeId", ["EventTypeId"])]
    [TableIndex("IX_RespConnectionEvent_Exception_Trgm", ["(lower(\"Exception\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespConnectionEvent_FailureTypeId", ["FailureTypeId"])]
    [TableIndex("IX_RespConnectionEvent_Message_Trgm", ["(lower(\"Message\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespConnectionEvent_OccurredDate", ["OccurredDate"])]
    public class RespConnectionEvent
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
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? EventTypeId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(3)]
        public string EndPoint { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? ConnectionTypeId { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? FailureTypeId { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(6)]
        public string Origin { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(2048)")]
        [Nullable]
        [Key(7)]
        public string Message { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(4000)")]
        [Nullable]
        [Key(8)]
        public string Exception { get; set; }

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

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? RetryCount { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? BackoffMilliseconds { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? TransactionsImpacted { get; set; }
    }
}