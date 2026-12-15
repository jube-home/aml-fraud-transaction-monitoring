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
        "One setting of the platform as one running instance (one node, named by its host name) reports it, with the override a landlord has set for it centrally. Each instance writes a row for every setting when it starts and again whenever what it is running changes, so the table shows what every node is running. A node reads its own overrides on a timer and applies them to the running process; an override is applied after boot, so the value in the compose file or environment must also be changed before the next restart when it names something that no longer exists. The table holds no secrets: the value reported is always the value before any [@Token@] placeholder is replaced, so the placeholder is stored and never the secret it names. Nothing in this table is ever removed physically; clearing an override empties OverrideValue.")]
    [PrimaryKeyConstraint("PK_EnvironmentSetting")]
    [TableIndex("UX_EnvironmentSetting_Guid", ["Guid"], Unique = true)]
    [TableIndex("UX_EnvironmentSetting_Instance_Key", ["Instance", "Key"], Unique = true)]
    public class EnvironmentSetting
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
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment(
            "The instance that reports the setting: the host name of the node. Rows of an instance that has stopped remain, with the date it last reported.")]
        [Key(2)]
        public string Instance { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment(
            "The name of the setting, the same as its environment variable, such as ConnectionString or EnvironmentSettingRefreshSeconds. Only a registered setting is ever written.")]
        [Key(3)]
        public string Key { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(4000)")]
        [Nullable]
        [ColumnComment(
            "What the instance is running, before any [@Token@] placeholder is replaced with the content of its secret file. Null when the setting has no value.")]
        [Key(4)]
        public string Value { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (EnvironmentSettingSource): 1 Default, the value in the code; 2 Environment variable, the value the process was started with; 3 Override, the value a landlord set in this table and the instance applied.")]
        [Key(5)]
        public short SourceId { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(4000)")]
        [Nullable]
        [ColumnComment(
            "The value a landlord has asked this instance to run, replacing the environment variable. Null when there is no override.")]
        [Key(6)]
        public string OverrideValue { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the instance last reported this row.")]
        [Key(7)]
        public DateTime ReportedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "The number of the latest change made to the override of this row, counting every set and clear. It does not change when the instance reports, so it is safe to use to stop two landlords saving over each other.")]
        [Key(8)]
        public int Version { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the instance first reported the setting.")]
        [Key(9)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(450)")]
        [NotNull]
        [ColumnComment("Who created the row. Administrator for a row an instance reported itself.")]
        [Key(10)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the override was last changed.")]
        [Key(11)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The landlord user who last changed the override.")]
        [Key(12)]
        public string UpdatedUser { get; set; }
    }
}