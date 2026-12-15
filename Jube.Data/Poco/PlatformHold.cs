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
        "The platform hold switch: always exactly one row. While Held is true every node parks the transaction flow and every looping task at its next pause point, so that the database or the cache can be migrated underneath a running platform without losing a transaction. Pages and calls to the application programming interface other than those needed to release the hold are turned away with a maintenance response. The row is read by every node on a short timer and once at boot, so it is the one place the switch lives. Nothing in this table is ever removed physically.")]
    [PrimaryKeyConstraint("PK_PlatformHold")]
    [TableIndex("UX_PlatformHold_Guid", ["Guid"], Unique = true)]
    public class PlatformHold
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
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("false")]
        [ColumnComment("True while the platform is held. False when it is running as normal.")]
        [Key(2)]
        public bool Held { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Why the platform was held, written by the landlord who held it. Required when Held is set to true. Kept when the hold is released, so the row shows the reason for the latest hold.")]
        [Key(3)]
        public string Reason { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "The number of the latest change made to the switch, counting every hold and release. It is the guard that stops two landlords saving over each other.")]
        [Key(4)]
        public int Version { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the row was created, by the migration.")]
        [Key(5)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(450)")]
        [NotNull]
        [ColumnComment("Who created the row. Administrator, as the migration made it.")]
        [Key(6)]
        public string CreatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the switch was last changed.")]
        [Key(7)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The landlord user who last changed the switch.")]
        [Key(8)]
        public string UpdatedUser { get; set; }
    }
}