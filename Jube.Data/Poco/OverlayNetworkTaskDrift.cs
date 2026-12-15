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
        "Comparison of what DNS resolves a service to against what Swarm says its tasks are, which is how a stale overlay network entry is caught before it causes intermittent failures.")]
    [PrimaryKeyConstraint("PK_OverlayNetworkTaskDrift")]
    [TableIndex("IX_OverlayNetworkTaskDrift_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_OverlayNetworkTaskDrift_IsConsistent", ["IsConsistent"])]
    [TableIndex("IX_OverlayNetworkTaskDrift_ServiceName_Trgm", ["(lower(\"ServiceName\")) gin_trgm_ops"],
        Method = "gin")]
    public class OverlayNetworkTaskDrift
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
        public string ServiceName { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(3)]
        public string DnsResolvedAddresses { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(4)]
        public string SwarmTaskAddresses { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(5)]
        public string AddressesOnlyInDns { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(1024)")]
        [Nullable]
        [Key(6)]
        public string AddressesOnlyInSwarm { get; set; }

        [Column(Order = 8)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(7)]
        public bool? IsConsistent { get; set; }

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