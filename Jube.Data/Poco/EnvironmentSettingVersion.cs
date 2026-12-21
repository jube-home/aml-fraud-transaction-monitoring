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
        "The append only history of every change made to the override of a setting: one row per set and clear, with who made it and when. The (instance, key, version) triple is unique, which is what stops two landlords saving over each other silently.")]
    [PrimaryKeyConstraint("PK_EnvironmentSettingVersion")]
    [ForeignKeyConstraint("FK_EnvironmentSettingVersion_EnvironmentSettingId_EnvironmentSe", ["EnvironmentSettingId"],
        "EnvironmentSetting", ["Id"])]
    [TableIndex("UX_EnvironmentSettingVersion_Instance_Key_Version", ["Instance", "Key", "Version"], Unique = true)]
    public class EnvironmentSettingVersion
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
        [NotNull]
        [ColumnComment("The setting row the change was made to, matching EnvironmentSetting.Id.")]
        [Key(1)]
        public int EnvironmentSettingId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("The instance the change applied to.")]
        [Key(2)]
        public string Instance { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment("The name of the setting the change applied to.")]
        [Key(3)]
        public string Key { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(4000)")]
        [Nullable]
        [ColumnComment("The override the setting took with this change; null when the change cleared the override.")]
        [Key(4)]
        public string OverrideValue { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The number of the change for this instance and key.")]
        [Key(5)]
        public int Version { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (EnvironmentSettingAction): 1 Set, an override was set; 2 Clear, the override was removed.")]
        [Key(6)]
        public short ActionId { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "1 when the landlord applied the change to every instance that reports the key in one action, otherwise 0.")]
        [Key(7)]
        public short AllInstances { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the change was made.")]
        [Key(8)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(450)")]
        [NotNull]
        [ColumnComment("The landlord user who made the change.")]
        [Key(9)]
        public string CreatedUser { get; set; }
    }
}