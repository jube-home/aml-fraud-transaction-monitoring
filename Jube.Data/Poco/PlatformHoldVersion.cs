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
        "The append only history of every change made to the platform hold switch: one row per hold and per release, with who made it, when and why. The (platform hold, version) pair is unique, which is what stops two landlords saving over each other silently.")]
    [PrimaryKeyConstraint("PK_PlatformHoldVersion")]
    [ForeignKeyConstraint("FK_PlatformHoldVersion_PlatformHoldId_PlatformHold_Id", ["PlatformHoldId"], "PlatformHold",
        ["Id"])]
    [TableIndex("UX_PlatformHoldVersion_PlatformHoldId_Version", ["PlatformHoldId", "Version"], Unique = true)]
    public class PlatformHoldVersion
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
        [ColumnComment("The switch row the change was made to, matching PlatformHold.Id.")]
        [Key(1)]
        public int PlatformHoldId { get; set; }

        [Column(Order = 3)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnComment("True when the change held the platform, false when it released it.")]
        [Key(2)]
        public bool Held { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("The reason given with the change. Null for a release made without one.")]
        [Key(3)]
        public string Reason { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The number of the change.")]
        [Key(4)]
        public int Version { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the change was made.")]
        [Key(5)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(450)")]
        [NotNull]
        [ColumnComment("The landlord user who made the change.")]
        [Key(6)]
        public string CreatedUser { get; set; }
    }
}