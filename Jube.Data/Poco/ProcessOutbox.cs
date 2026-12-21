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
        "Durable queue of platform events waiting to be matched to hooks. A host writes a row in the same database transaction as the change that caused it, so the event is never lost, and a background starter drains the table with retry and back-off. Dead rows are visible with a reason code.")]
    [PrimaryKeyConstraint("PK_ProcessOutbox")]
    [TableIndex("IX_ProcessOutbox_CreatedDate", ["CreatedDate"], Predicate = "\"StatusId\" = 3")]
    [TableIndex("IX_ProcessOutbox_StatusId_NextAttemptDate", ["StatusId", "NextAttemptDate"])]
    public class ProcessOutbox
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
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "The platform event: 1 case created, 2 case status changed, 3 case closed, 4 case note added, 5 case form submitted, 6 case assigned, 7 case escalated, 8 case checklist SLA breached, 9 case research recorded, 10 case diary changed, 11 case payment hold decided, 12 case macro run, 13 case override requested, 14 case reopened, 15 case override decided, 16 process task overdue, 17 activation rule matched.")]
        [Key(2)]
        public short EventKindId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The scope of the event that hooks can be narrowed to, such as the case workflow id. Null when the event has none.")]
        [Key(3)]
        public int? ScopeId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment("The business key of the event, such as the case id.")]
        [Key(4)]
        public string BusinessKey { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("JSON of the values of the event offered to hooks as process variables.")]
        [Key(5)]
        public string VariablesJson { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user whose action caused the event.")]
        [Key(6)]
        public string Actor { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment(
            "Set when the event was caused by a step of a running process. Hooks that are not re-entrant ignore such events.")]
        [Key(7)]
        public string OriginProcessInstanceId { get; set; }

        [Column(Order = 9)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("Identifier that ties the event to the instances and emissions that follow from it.")]
        [Key(8)]
        public Guid CorrelationId { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(9)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("1 pending, 2 processing, 3 done, 4 dead after repeated failure.")]
        [Key(10)]
        public short StatusId { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many times handling has been attempted.")]
        [Key(11)]
        public int Attempts { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the event will next be tried (UTC).")]
        [Key(12)]
        public DateTime NextAttemptDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "Until when the starter that picked the event up holds it (UTC), after which another may take it. Null when it is not held.")]
        [Key(13)]
        public DateTime? LockedUntilDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment("Why the row is dead or last failed, as a short code rather than error text.")]
        [Key(14)]
        public string ReasonCode { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many hooks matched the event, once handled.")]
        [Key(15)]
        public int? HooksMatched { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many of the matched hooks started or correlated a process.")]
        [Key(16)]
        public int? HooksFired { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When handling finished (UTC). Null until then.")]
        [Key(17)]
        public DateTime? CompletedDate { get; set; }
    }
}