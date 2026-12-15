/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
        "One row for each process user task a person has completed through Jube, keyed by the engine's task id. It is what makes completing a task safe to retry: the form entry is saved once and its id is recorded here, so a retry after the engine call failed completes the task without saving the entry again.")]
    [PrimaryKeyConstraint("PK_ProcessTaskCompletion")]
    [TableIndex("IX_ProcessTaskCompletion_AcknowledgedDate", ["AcknowledgedDate"],
        Predicate = "\"AcknowledgedDate\" IS NOT NULL")]
    [TableIndex("UX_ProcessTaskCompletion_Tenant_EngineTask", ["TenantRegistryId", "EngineTaskId"], Unique = true,
        Predicate = "\"Deleted\" = 0")]
    public class ProcessTaskCompletion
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
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment("The id the process engine gave the instance the task belongs to.")]
        [Key(3)]
        public string ProcessInstanceId { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The case form entry the person submitted for the task, once saved. Null for a task with no form or before the entry was saved.")]
        [Key(4)]
        public int? FormEntryId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("The user who completed the task.")]
        [Key(5)]
        public string CompletedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the completion was first attempted (UTC).")]
        [Key(6)]
        public DateTime StartedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the engine accepted the completion. Null means the engine has not yet been told, and the next attempt reports it.")]
        [Key(7)]
        public DateTime? AcknowledgedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The id of the step in the process diagram that the person completed. A step that requires a different person refuses someone who completed any other step of the instance, but not someone who completed this same step on an earlier turn of a rework loop. Null on rows written before the column existed, which are treated as other steps.")]
        [Key(8)]
        public string TaskDefinitionKey { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(9)]
        public byte Deleted { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(10)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.")]
        [Key(11)]
        public string DeletedUser { get; set; }
    }
}