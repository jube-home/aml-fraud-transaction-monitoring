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
        "Audit history for TenantRegistry. On update the superseded TenantRegistry row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. TenantRegistryId points back at the live row. See TenantRegistry for what the columns mean.")]
    [PrimaryKeyConstraint("PK_TenantRegistryVersion")]
    [TableIndex("IX_TenantRegistryVersion_TenantRegistryId", ["TenantRegistryId"])]
    public class TenantRegistryVersion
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
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string UpdatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string DeletedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(9)]
        public byte? Active { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(10)]
        public byte? Locked { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(11)]
        public byte? Deleted { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(12)]
        public byte? Landlord { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [NotNull]
        [Key(13)]
        public int? Version { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(2048)")]
        [Nullable]
        [ColumnComment(
            "Landlord-set base URL that this Tenant's HTTP Adaptation endpoints are appended to. Null falls back to the HttpAdaptationUrl environment setting. Must be https, public, and carry no credentials, query or fragment.")]
        [Key(14)]
        public string HttpAdaptationUrl { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Landlord-set timeout in milliseconds for this Tenant's HTTP Adaptation calls. Null falls back to the HttpAdaptationTimeout environment setting.")]
        [Key(15)]
        public int? HttpAdaptationTimeoutMilliseconds { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "When 1 or null the TLS certificate of this Tenant's HTTP Adaptation endpoint is validated. 0 disables validation. Only applies when HttpAdaptationUrl is set on the Tenant.")]
        [Key(16)]
        public byte? HttpAdaptationValidateSsl { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnDefault("1")]
        [ColumnComment(
            "Landlord-set data-protection switch. When 1 or null the engine may send IP addresses from this Tenant's transactions to the remote Svirfd service. 0 means no remote Svirfd lookup is made for this Tenant (local and directory lookups are unaffected).")]
        [Key(17)]
        public byte? SvirfdRemoteLookupsEnabled { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnDefault("0")]
        [ColumnComment(
            "Landlord-set. Enumeration (ProcessTaskEmailMode): 0 or null use the installation setting (the ProcessTaskEmail Environment Variable), 1 email people in this Tenant about process tasks waiting for them or overdue, 2 never email them.")]
        [Key(18)]
        public byte? ProcessTaskEmailModeId { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnDefault("0")]
        [ColumnComment(
            "Landlord-set. Enumeration (ProcessTaskEmailLanguage): the language of the process task emails sent to people in this Tenant. 0 or null use the installation setting (the ProcessTaskEmailLanguage Environment Variable), 1 English, 2 Polish, 3 Arabic, 4 Georgian, 5 Indonesian, 6 Swedish, 7 Urdu, 8 Hindi, 9 French, 10 Spanish.")]
        [Key(19)]
        public byte? ProcessTaskEmailLanguageId { get; set; }

        [Column(Order = 21)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Tenant Registry carried at the moment this superseded version was copied out of the live row in TenantRegistry.")]
        [Key(20)]
        public string Description { get; set; }
    }
}