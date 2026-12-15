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
        "The append only history of every change made to an Ask Jooby setting: one row per set, reset and revert, with who made it, when, and the optional note they gave. A revert writes a new row that points at the version it restored, so the history shows both the change and the reason for undoing it. The (tenant, key, version) triple is unique, which is what stops two administrators saving over each other silently.")]
    [PrimaryKeyConstraint("PK_AskJoobySettingVersion")]
    [ForeignKeyConstraint("FK_AskJoobySettingVersion_AskJoobySettingId_AskJoobySetting_Id", ["AskJoobySettingId"],
        "AskJoobySetting", ["Id"])]
    [ForeignKeyConstraint("FK_AskJoobySettingVersion_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_AskJoobySettingVersion_AskJoobySettingId_Version", ["AskJoobySettingId", "Version DESC"])]
    [TableIndex("IX_AskJoobySettingVersion_TenantRegistryId", ["TenantRegistryId"])]
    [TableIndex("UX_AskJoobySettingVersion_Tenant_Key_Version",
        ["(COALESCE(\"TenantRegistryId\", 0))", "Key", "Version"], Unique = true, Predicate = "\"Deleted\" = 0")]
    public class AskJoobySettingVersion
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
            "The override row this change was made to. After a reset and a later new override these differ for the same key.")]
        [Key(1)]
        public int? AskJoobySettingId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The tenant the change applied to, or null when it applied to every tenant.")]
        [Key(2)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment(
            "The name of the setting, the same as its environment variable, such as AskJoobyRootWallClockSeconds. A key the catalogue does not know is ignored.")]
        [Key(3)]
        public string Key { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(2000)")]
        [Nullable]
        [ColumnComment("The value the setting took with this change, null when the change was a reset to the default.")]
        [Key(4)]
        public string Value { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The number of the latest change made to this key for this tenant or globally, counting every set, reset and revert. It continues to increase after a reset, so the history of a key never repeats a number.")]
        [Key(5)]
        public int Version { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("1 set a new value, 2 reset to the default, 3 revert to the value of an earlier version.")]
        [Key(6)]
        public short ActionId { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("For a revert, the version number whose value was restored. Null for any other action.")]
        [Key(7)]
        public int? RevertedFromVersion { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("The reason the administrator gave for the change, up to 500 characters. Optional.")]
        [Key(8)]
        public string ChangeNote { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(10)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 always for a history row. The column exists for conformity with the rest of the schema; history is never deleted.")]
        [Key(11)]
        public byte Deleted { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the override was reset, in UTC.")]
        [Key(12)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who reset the override.")]
        [Key(13)]
        public string DeletedUser { get; set; }
    }
}