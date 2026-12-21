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
        "An override of one Ask Jooby setting, made in the application rather than in the environment. Each row applies to one tenant only. The value a turn uses is the tenant row, else an environment variable that was explicitly set, else the built in default. The meaning, range and default of each key are held in the code catalogue of settings, not in this table. Resetting a setting to its default logically deletes the row; nothing is removed physically.")]
    [PrimaryKeyConstraint("PK_AskJoobySetting")]
    [ForeignKeyConstraint("FK_AskJoobySetting_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_AskJoobySetting_TenantRegistryId", ["TenantRegistryId"])]
    [TableIndex("UX_AskJoobySetting_Tenant_Key", ["(COALESCE(\"TenantRegistryId\", 0))", "Key"], Unique = true,
        Predicate = "\"Deleted\" = 0")]
    public class AskJoobySetting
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
        [ColumnComment("The tenant the override applies to.")]
        [Key(1)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment(
            "The name of the setting, the same as its environment variable, such as AskJoobyRootWallClockSeconds. A key the catalogue does not know is ignored.")]
        [Key(2)]
        public string Key { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(2000)")]
        [NotNull]
        [ColumnComment(
            "The overriding value as invariant culture text: a whole number, a decimal with a full stop, or True or False. A value outside the range the catalogue allows is ignored and shown as invalid.")]
        [Key(3)]
        public string Value { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The number of the latest change made to this key for this tenant or globally, counting every set, reset and revert. It continues to increase after a reset, so the history of a key never repeats a number.")]
        [Key(4)]
        public int Version { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(6)]
        public string CreatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(8)]
        public string UpdatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the override is in force, 1 once it has been reset to the default. The application database role has no DELETE grant, so nothing in this table is ever removed physically.")]
        [Key(9)]
        public byte Deleted { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the override was reset, in UTC.")]
        [Key(10)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who reset the override.")]
        [Key(11)]
        public string DeletedUser { get; set; }
    }
}