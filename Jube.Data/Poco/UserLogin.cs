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
        "One login attempt, successful or not, with the addresses and user agent it came from and why it failed.")]
    [PrimaryKeyConstraint("PK_UserLogin")]
    [TableIndex("IX_UserLogin_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_UserLogin_CreatedUser", ["CreatedUser"])]
    [TableIndex("IX_UserLogin_CreatedUser_Trgm", ["(lower(\"CreatedUser\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_UserLogin_FailureMessage_Trgm", ["(lower(\"FailureMessage\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_UserLogin_RemoteIp_Trgm", ["(lower(\"RemoteIp\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_UserLogin_UserAgent_Trgm", ["(lower(\"UserAgent\")) gin_trgm_ops"], Method = "gin")]
    public class UserLogin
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
        [ColumnType("text")]
        [Nullable]
        [Key(1)]
        public string CreatedUser { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string RemoteIp { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string LocalIp { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string UserAgent { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int FailureTypeId { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(7)]
        public byte Failed { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? AuthenticationTypeId { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(2048)")]
        [Nullable]
        [Key(10)]
        public string FailureMessage { get; set; }
    }
}