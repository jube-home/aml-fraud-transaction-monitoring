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
        "How the OpenTelemetry exporter itself is faring per signal: how many dispatches succeeded, failed or were dropped, and how long they took. A rising DroppedCount means telemetry is being lost in transit.")]
    [PrimaryKeyConstraint("PK_OtlpDispatchCounter")]
    [TableIndex("IX_OtlpDispatchCounter_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_OtlpDispatchCounter_SignalId", ["SignalId"])]
    public class OtlpDispatchCounter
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
        [ColumnType("integer")]
        [Nullable]
        [Key(1)]
        public int? SignalId { get; set; }

        [Column(Order = 3)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(2)]
        public long? Count { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(3)]
        public long? SuccessCount { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(4)]
        public long? FailureCount { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(5)]
        public long? ItemCount { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? DroppedCount { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long? TotalMicroseconds { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(8)]
        public long? MinMicroseconds { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? MaxMicroseconds { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(11)]
        public string Instance { get; set; }
    }
}