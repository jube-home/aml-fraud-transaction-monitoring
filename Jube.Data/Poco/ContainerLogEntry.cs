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
        "Log lines captured from container standard output and standard error for the observability pages, one row per line, with the container it came from.")]
    [PrimaryKeyConstraint("PK_ContainerLogEntry")]
    [TableIndex("IX_ContainerLogEntry_ContainerName_Trgm", ["(lower(\"ContainerName\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_ContainerLogEntry_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_ContainerLogEntry_Message_Trgm", ["(lower(\"Message\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_ContainerLogEntry_OccurredDate", ["OccurredDate"])]
    [TableIndex("IX_ContainerLogEntry_StreamTypeId", ["StreamTypeId"])]
    public class ContainerLogEntry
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
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(2)]
        public string ContainerName { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? StreamTypeId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(4096)")]
        [Nullable]
        [Key(4)]
        public string Message { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(6)]
        public string Instance { get; set; }
    }
}