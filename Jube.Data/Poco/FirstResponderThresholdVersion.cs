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
        "The append only history of every change made to the threshold of a first responder check: one row per set, reset and revert, with who made it, when, and the optional note they gave. The (key, version) pair is unique, which is what stops two landlords saving over each other silently.")]
    [PrimaryKeyConstraint("PK_FirstResponderThresholdVersion")]
    [ForeignKeyConstraint("FK_FirstResponderThresholdVersion_FirstResponderThreshold", ["FirstResponderThresholdId"],
        "FirstResponderThreshold", ["Id"])]
    [TableIndex("UX_FirstResponderThresholdVersion_Key_Version", ["Key", "Version"], Unique = true)]
    public class FirstResponderThresholdVersion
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
        [ColumnComment(
            "The override row the change was made to, matching FirstResponderThreshold.Id. After a reset and a later new override these differ for the same key.")]
        [Key(1)]
        public int FirstResponderThresholdId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment("The key of the check the change applied to.")]
        [Key(2)]
        public string Key { get; set; }

        [Column(Order = 4)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "The threshold the check took with this change; null when the change was a reset or only switched the check off.")]
        [Key(3)]
        public double? OverrideValue { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("1 when the check was left evaluated by this change, 0 when it was switched off.")]
        [Key(4)]
        public byte Active { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The number of the change for this key.")]
        [Key(5)]
        public int Version { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (FirstResponderThresholdAction): 1 Set, an override was set; 2 Reset, the check went back to its default; 3 Revert, the override of an earlier version was restored.")]
        [Key(6)]
        public short ActionId { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("For a revert, the version number whose override was restored. Null for any other action.")]
        [Key(7)]
        public int? RevertedFromVersion { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("The reason the landlord gave for the change, up to 500 characters. Optional.")]
        [Key(8)]
        public string ChangeNote { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the change was made.")]
        [Key(9)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(450)")]
        [NotNull]
        [ColumnComment("The landlord user who made the change.")]
        [Key(10)]
        public string CreatedUser { get; set; }
    }
}