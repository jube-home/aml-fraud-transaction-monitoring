/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
        "The latch that proves a tenant has been given the default content of one area: one live row per tenant and area, written in the same transaction as the copy of the templates, so a tenant is provisioned at most once and the provisioning button becomes a reset afterwards. Also the record of who provisioned, when, and how many times the defaults have been reset. Tenant owned; the templates themselves are global and hold no tenant. Nothing is ever removed physically.")]
    [PrimaryKeyConstraint("PK_DefaultProvision")]
    [ForeignKeyConstraint("FK_DefaultProvision_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("UX_DefaultProvision_Guid", ["Guid"], Unique = true)]
    [TableIndex("UX_DefaultProvision_Tenant_Area", ["TenantRegistryId", "DefaultAreaId"], Unique = true,
        Predicate = "\"Deleted\" = 0")]
    public class DefaultProvision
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
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The public identity of the row.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The tenant that was provisioned. Always the tenant of the session that pressed the button, never a value the client supplied.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (DefaultArea): 1 Visualisation, 2 Process, 3 Role, 4 WorkingCalendar. The family of default content the tenant was given.")]
        [Key(3)]
        public short DefaultAreaId { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the templates of the area were first copied into the tenant.")]
        [Key(4)]
        public DateTime ProvisionedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("The user who provisioned the area, or Administrator for the demonstration tenant.")]
        [Key(5)]
        public string ProvisionedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the defaults of the area were last reset. Null until the first reset.")]
        [Key(6)]
        public DateTime? ResetDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who last reset the area. Null until the first reset.")]
        [Key(7)]
        public string ResetUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "How many times the defaults of the area have been reset: 0 when only provisioned. Part of the Guid of every copied row, so a reset never reuses the Guid of a row it replaced.")]
        [Key(8)]
        public int Generation { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("The number of the latest change made to the row, counting the provision as 1.")]
        [Key(9)]
        public int Version { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the row was written.")]
        [Key(10)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("The user who wrote the row.")]
        [Key(11)]
        public string CreatedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant.")]
        [Key(12)]
        public byte Deleted { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(13)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the row.")]
        [Key(14)]
        public string DeletedUser { get; set; }
    }
}