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
        "A process attached to one case workflow form, macro or status, or a process that decides closing the cases of a case workflow, set up on that entity and elective: nothing happens until a row exists and is enabled. Keyed by the entity's stable guid, which is the same across its versions, so the versioned entity tables are untouched. A form, macro or status binding maintains one managed hook that does the starting; a case workflow binding has no hook and is consulted when a case is closed.")]
    [PrimaryKeyConstraint("PK_ProcessBinding")]
    [TableIndex("UX_ProcessBinding_Entity", ["TenantRegistryId", "EntityKindId", "EntityGuid", "DecisionKindId"],
        Unique = true, Predicate = "\"Deleted\" = 0")]
    public class ProcessBinding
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
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (ProcessBindingEntityKind): 1 case workflow form, 2 case workflow macro, 3 case workflow status, 4 case workflow, 5 case workflow action (the category a note is filed under), 6 model, 7 release hook of a model.")]
        [Key(3)]
        public short EntityKindId { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The guid of the form, macro, status or case workflow the process is attached to.")]
        [Key(4)]
        public Guid EntityGuid { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment(
            "The BPMN process id the binding starts or asks to decide. Its latest version must be approved.")]
        [Key(5)]
        public string DefinitionKey { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "1 starts a process when the entity is used (form submitted, macro run, case moved into the status). 2 asks a process to decide: closing a case of the workflow becomes a decision request that the process applies or rejects.")]
        [Key(6)]
        public short ModeId { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "JSON that maps values of the event to the variables the process is started with. Null passes the standard variables only.")]
        [Key(7)]
        public string VariableMappingJson { get; set; }

        [Column(Order = 9)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnComment(
            "True lets the binding react to a use of the entity that was itself caused by a process step. False prevents loops.")]
        [Key(8)]
        public bool ReEntrant { get; set; }

        [Column(Order = 10)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnComment("False switches the binding off without removing it.")]
        [Key(9)]
        public bool Enabled { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [Key(11)]
        public string CreatedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [Key(13)]
        public string UpdatedUser { get; set; }

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 for a process started when the entity is used. Otherwise the decision a process takes in place of the action: 1 close, 2 status move, 3 reopen, 4 payment hold release, 5 payment hold refusal, 6 form, 7 macro, 8 note, as in CaseDecisionRequest.KindId, and 9 the approval of a change to a model or to its configuration. One binding per entity and decision.")]
        [Key(14)]
        public short DecisionKindId { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "For a binding that starts a process (decision 0): 0 nothing, 1 the case may not be closed while the process it started is running, 2 (status bindings only) the case may not leave the status while it is running. Copied to the managed hook.")]
        [Key(15)]
        public short CompletionPolicyId { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Calculated by the application from ExpireAfterInterval and ExpireAfterValue on every write; kept for queries. For a binding that decides an action: the hours after which a request still waiting is expired. Null means it never expires by itself.")]
        [Key(16)]
        public int? ExpireAfterHours { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "For a binding that decides an action: the number of different people, other than the requester, who must have completed a task of the process before its apply step will act. At least 1. The diagram can ask for more through the requiredApprovers variable and never fewer.")]
        [Key(17)]
        public int RequiredApprovers { get; set; }

        [Column(Order = 19)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [ColumnComment(
            "For a binding that puts a model's approvals in the hands of a process: whether the ordinary Approve and Reject buttons still work beside the process. True leaves them usable.")]
        [Key(18)]
        public bool AllowOutside { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(19)]
        public byte Deleted { get; set; }

        [Column(Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(20)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 22)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.")]
        [Key(21)]
        public string DeletedUser { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(22)]
        public int? ImportId { get; set; }

        [Column(Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Unit of the wait before a request expires: h hours, d days. Read with ExpireAfterValue.")]
        [Key(23)]
        public string ExpireAfterInterval { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many ExpireAfterInterval units the wait before a request expires lasts. Null means a waiting request never expires by itself.")]
        [Key(24)]
        public int? ExpireAfterValue { get; set; }
    }
}