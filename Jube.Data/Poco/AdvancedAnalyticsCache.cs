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
        "Packed datasets the Advanced Analytics tooling has materialised and may reuse, addressed by Guid and expiring at ExpiryDate. Data holds the packed rows rather than readable values, so read Rows, Columns and SizeBytes for shape and go to the owning run for meaning.")]
    [PrimaryKeyConstraint("PK_AdvancedAnalyticsCache")]
    [UniqueConstraint("UQ_AdvancedAnalyticsCache_Guid", ["Guid"])]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsCache_TenantRegistry", ["TenantRegistryId"], "TenantRegistry", ["Id"])]
    [TableIndex("IX_AdvancedAnalyticsCache_ExpiryDate", ["ExpiryDate"])]
    [TableIndex("IX_AdvancedAnalyticsCache_ExpiryDate_Live", ["ExpiryDate"], Predicate = "\"Deleted\" = 0")]
    [TableIndex("IX_AdvancedAnalyticsCache_Tenant", ["TenantRegistryId"])]
    public class AdvancedAnalyticsCache
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [NotNull]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("bytea")]
        [NotNull]
        [Key(3)]
        public byte[] Data { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [Key(4)]
        public int Rows { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [Key(5)]
        public int Columns { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [Key(6)]
        public int PackingVersion { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [NotNull]
        [Key(7)]
        public long SizeBytes { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(8)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string CreatedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(10)]
        public DateTime ExpiryDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(11)]
        public byte Deleted { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(12)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the row, or the user or process that swept it.")]
        [Key(13)]
        public string DeletedUser { get; set; }
    }
}