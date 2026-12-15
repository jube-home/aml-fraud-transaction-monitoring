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
        "Entries from the Redis slow log, with the command, how long it took and which client issued it, broken out by command and key name so a slow pattern can be grouped.")]
    [PrimaryKeyConstraint("PK_RespSlowOperation")]
    [TableIndex("IX_RespSlowOperation_ClientAddress_Trgm", ["(lower(\"ClientAddress\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespSlowOperation_ClientName_Trgm", ["(lower(\"ClientName\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespSlowOperation_CommandName_Trgm", ["(lower(\"CommandName\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespSlowOperation_Command_Trgm", ["(lower(\"Command\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespSlowOperation_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_RespSlowOperation_KeyName_Trgm", ["(lower(\"KeyName\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RespSlowOperation_OccurredDate", ["OccurredDate"])]
    public class RespSlowOperation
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
        [ColumnType("bigint")]
        [Nullable]
        [Key(1)]
        public long? RespSlowLogId { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? OccurredDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(3)]
        public long? DurationMicroseconds { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(4)]
        public string Command { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(5)]
        public string ClientAddress { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(6)]
        public string ClientName { get; set; }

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

        [Column(Order = 10)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(9)]
        public string CommandName { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(10)]
        public string KeyName { get; set; }
    }
}