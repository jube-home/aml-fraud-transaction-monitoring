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
        "The heartbeat and last synchronised time of each engine node for a tenant, which is how a node that has stopped taking configuration changes is spotted.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelSynchronisationNodeStatusEntry")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelSynchronisationNodeStatusEntry_TenantRegi", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    public class EntityAnalysisModelSynchronisationNodeStatusEntry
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
        [ColumnType("text")]
        [Nullable]
        [Key(1)]
        public string Instance { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? HeartbeatDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? SynchronisedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(5)]
        public byte Deleted { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(6)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the row, or the user or process that swept it.")]
        [Key(7)]
        public string DeletedUser { get; set; }
    }
}