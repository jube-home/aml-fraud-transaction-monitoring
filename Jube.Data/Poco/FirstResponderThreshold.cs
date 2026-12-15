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
        "An override a landlord has made to one check of the first responder catalogue, for the whole installation. A row exists only for a check that has been overridden; a check with no live row uses the threshold in the code catalogue. The meaning, comparison, unit and default threshold of each key are held in the code catalogue, not in this table. Resetting a check to its default logically deletes the row; nothing is removed physically.")]
    [PrimaryKeyConstraint("PK_FirstResponderThreshold")]
    [TableIndex("UX_FirstResponderThreshold_Guid", ["Guid"], Unique = true)]
    [TableIndex("UX_FirstResponderThreshold_Key", ["Key"], Unique = true, Predicate = "\"Deleted\" = 0")]
    public class FirstResponderThreshold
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
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment(
            "The stable key of the check in the code catalogue, for example Runtime.CpuShare, matching FirstResponderResult.CheckKey. A key the catalogue no longer knows is ignored.")]
        [Key(2)]
        public string Key { get; set; }

        [Column(Order = 4)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "The threshold a landlord has asked the check to use instead of the default in the code, in the unit of the check. Null when the override only switches the check off.")]
        [Key(3)]
        public double? OverrideValue { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "1 when the check is evaluated; 0 when a landlord has switched it off, so it is never compared and never matches.")]
        [Key(4)]
        public byte Active { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "The number of the latest change made to this check, counting every set, reset and revert. It continues to increase after a reset, and is what stops two landlords saving over each other.")]
        [Key(5)]
        public int Version { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the override was first made.")]
        [Key(6)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(450)")]
        [NotNull]
        [ColumnComment("The landlord user who first made the override.")]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the override was last changed.")]
        [Key(8)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The landlord user who last changed the override.")]
        [Key(9)]
        public string UpdatedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("0 for a live override; 1 once it has been reset to the default.")]
        [Key(10)]
        public byte Deleted { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the override was reset.")]
        [Key(11)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The landlord user who reset the override.")]
        [Key(12)]
        public string DeletedUser { get; set; }
    }
}