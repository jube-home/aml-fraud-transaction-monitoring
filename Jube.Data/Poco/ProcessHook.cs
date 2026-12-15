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
        "A case event: a rule that starts a process, or correlates a message into a waiting one, when a platform event of a given kind happens, for example when a case is created. Case events are the only way events reach the process engine. A case event may name only a definition whose latest version is approved, and may map only the variables the event is declared to expose.")]
    [PrimaryKeyConstraint("PK_ProcessHook")]
    [TableIndex("IX_ProcessHook_BindingId", ["BindingId"])]
    [TableIndex("IX_ProcessHook_TenantRegistryId_EventKindId", ["TenantRegistryId", "EventKindId"])]
    public class ProcessHook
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
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "The platform event the case event listens to. The platform event: 1 case created, 2 case status changed, 3 case closed, 4 case note added, 5 case form submitted, 6 case assigned, 7 case escalated, 8 case checklist SLA breached, 9 case research recorded, 10 case diary changed, 11 case payment hold decided, 12 case macro run, 13 case override requested, 14 case reopened, 15 case override decided, 16 process task overdue, 17 activation rule matched.")]
        [Key(4)]
        public short EventKindId { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The case workflow the case event belongs to, by id. For activation rule matched, a model id. Null on an older case event that applies to every scope.")]
        [Key(5)]
        public int? ScopeId { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "1 starts a new process instance, 2 correlates a message into the instance already waiting for the case.")]
        [Key(6)]
        public short ModeId { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment(
            "The BPMN process id the case event starts, or for mode 2 the process expected to be waiting. Its latest version must be approved.")]
        [Key(7)]
        public string DefinitionKey { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment("The message to correlate, for mode 2 only.")]
        [Key(8)]
        public string MessageName { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "JSON that maps values of the event to the variables passed to the process. Null passes the standard variables only.")]
        [Key(9)]
        public string VariableMappingJson { get; set; }

        [Column(Order = 11)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("false")]
        [ColumnComment(
            "False means the case event ignores events that were caused by a process step, which is what stops a process that changes a case from starting itself again through the same case event.")]
        [Key(10)]
        public bool ReEntrant { get; set; }

        [Column(Order = 12)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [ColumnComment("False pauses the case event; events that arrive meanwhile are not queued for it.")]
        [Key(11)]
        public bool Enabled { get; set; }

        [Column(Order = 13)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [ColumnComment(
            "True means one instance per case from this case event however many times the event arrives; false means one per delivered event.")]
        [Key(12)]
        public bool DedupePerBusinessKey { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("60")]
        [ColumnComment(
            "The most instances the case event may start in a minute. Events beyond it are retried later rather than dropped.")]
        [Key(13)]
        public int MaxStartsPerMinute { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("100")]
        [ColumnComment(
            "The most instances of the case event's definition that may be running at once. Events beyond it are retried later rather than dropped.")]
        [Key(14)]
        public int MaxConcurrentInstances { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(16)]
        public string CreatedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(17)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(18)]
        public string UpdatedUser { get; set; }

        [Column(Order = 21)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Set when the case event is managed by a process binding on a form, macro or status; such a case event is changed only by changing the binding.")]
        [Key(19)]
        public int? BindingId { get; set; }

        [Column(Order = 22)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "What the case may not do while an instance this case event started for it is still running: 0 nothing, 1 it may not be closed, 2 it may not leave the status the case event's binding is on.")]
        [Key(20)]
        public short CompletionPolicyId { get; set; }

        [Column(Order = 23)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(21)]
        public byte Deleted { get; set; }

        [Column(Order = 24)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(22)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 25)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.")]
        [Key(23)]
        public string DeletedUser { get; set; }

        [Column(Order = 26)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(24)]
        public int? ImportId { get; set; }

        [Column(Order = 27)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this case event is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(25)]
        public string Description { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 20)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The case workflow form this case event belongs to, by the form's stable guid, which is the same across the form's versions. When set the case event fires only for a submission of that form, starting one process for each submission; this is how a form runs a process. Null for an ordinary case event.")]
        [Key(26)]
        public Guid? FormGuid { get; set; }
    }
}