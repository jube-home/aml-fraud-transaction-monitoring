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
        "Who claimed a process task and when, so a task held too long can be released and a supervisor can see how long it has been held. A row exists only while the task is claimed.")]
    [PrimaryKeyConstraint("PK_ProcessTaskClaim")]
    [TableIndex("UX_ProcessTaskClaim_Task", ["TenantRegistryId", "EngineTaskId"], Unique = true,
        Predicate = "\"Deleted\" = 0")]
    public class ProcessTaskClaim
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [Key(1)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment("The id the process engine gave the user task.")]
        [Key(2)]
        public string EngineTaskId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment("The user who holds the task.")]
        [Key(3)]
        public string ClaimedUser { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the task was claimed (UTC).")]
        [Key(4)]
        public DateTime ClaimedDate { get; set; }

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
        [ColumnComment(
            "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.")]
        [Key(7)]
        public string DeletedUser { get; set; }
    }
}