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
    [Table(Name = "HAProxyReachabilityProbe")]
    [MessagePackObject]
    [TableComment(
        "One probe of a target through HAProxy, with whether it connected, how long it took and the status it got back.")]
    [PrimaryKeyConstraint("PK_HAProxyReachabilityProbe")]
    [TableIndex("IX_HAProxyReachabilityProbe_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_HAProxyReachabilityProbe_HAProxyAddress_Trgm", ["(lower(\"HAProxyAddress\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_HAProxyReachabilityProbe_Success", ["Success"])]
    [TableIndex("IX_HAProxyReachabilityProbe_Target_Trgm", ["(lower(\"Target\")) gin_trgm_ops"], Method = "gin")]
    public class HaProxyReachabilityProbe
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
        [ColumnType("character varying(32)")]
        [Nullable]
        [Key(2)]
        public string Target { get; set; }

        [Column(Name = "HAProxyAddress", Order = 4)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [Key(3)]
        public string HaProxyAddress { get; set; }

        [Column(Order = 5)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(4)]
        public bool? Success { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(5)]
        public long? ConnectMicroseconds { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? HttpStatusCode { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(7)]
        public string ErrorMessage { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(9)]
        public string Instance { get; set; }
    }
}