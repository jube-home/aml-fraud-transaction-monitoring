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
        "Depth and dropped count for each in memory capture queue feeding the observability tables, sampled per instance. A rising DroppedCount means samples are being discarded because the writer cannot keep up, so the observability tables are incomplete for that period.")]
    [PrimaryKeyConstraint("PK_CaptureQueueHealth")]
    [TableIndex("IX_CaptureQueueHealth_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_CaptureQueueHealth_QueueId", ["QueueId"])]
    public class CaptureQueueHealth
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
        [ColumnComment(
            "Which capture queue the health sample is for. 1=Model invoke warning, 2=Case creation warning, 3=Archiver warning, 4=Redis sentinel event, 5=Redis connection event, 6=OpenTelemetry metric.")]
        [Key(1)]
        public int? QueueId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? QueueDepth { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(3)]
        public long? DroppedCount { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(5)]
        public string Instance { get; set; }
    }
}