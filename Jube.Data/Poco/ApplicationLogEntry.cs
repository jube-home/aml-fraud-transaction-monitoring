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
        "Application log lines captured from log4net into the database for the observability pages. One row per log event, with the level, the logger that raised it, the message and any exception. High volume and purged on a schedule, so it is a recent window rather than the whole history.")]
    [PrimaryKeyConstraint("PK_ApplicationLogEntry")]
    [TableIndex("IX_ApplicationLogEntry_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_ApplicationLogEntry_Exception_Trgm", ["(lower(\"Exception\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_ApplicationLogEntry_LoggerName_Trgm", ["(lower(\"LoggerName\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_ApplicationLogEntry_Message_Trgm", ["(lower(\"Message\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_ApplicationLogEntry_OccurredDate", ["OccurredDate"])]
    public class ApplicationLogEntry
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
        [ColumnType("character varying(16)")]
        [Nullable]
        [Key(2)]
        public string Level { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(3)]
        public string LoggerName { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(4)]
        public string ThreadContext { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(4096)")]
        [Nullable]
        [Key(5)]
        public string Message { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string Exception { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(8)]
        public string Instance { get; set; }
    }
}