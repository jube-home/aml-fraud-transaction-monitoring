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
        "One process Jube started on the process engine, for a business key such as a case id. StateId is 1 running, 2 completed, 3 terminated, 4 cancelled. The columns from CurrentStepKey to MirroredDate are a searchable copy of what the engine knows, refreshed about every 30 seconds while the instance runs, so it can be filtered and sorted without asking the engine; they can lag the engine by that long.")]
    [PrimaryKeyConstraint("PK_ProcessInstance")]
    [ForeignKeyConstraint("FK_ProcessInstance_DefinitionVersionId_ProcessDefinitionVersion", ["DefinitionVersionId"],
        "ProcessDefinitionVersion", ["Id"])]
    [TableIndex("IX_ProcessInstance_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_ProcessInstance_DefinitionVersionId", ["DefinitionVersionId"])]
    [TableIndex("IX_ProcessInstance_EndedDate_Ended", ["EndedDate"], Predicate = "\"EndedDate\" IS NOT NULL")]
    [TableIndex("IX_ProcessInstance_HookId", ["HookId"])]
    [TableIndex("IX_ProcessInstance_Running", ["TenantRegistryId", "BusinessKey", "StateId"])]
    [TableIndex("IX_ProcessInstance_TenantRegistryId_BusinessKey", ["TenantRegistryId", "BusinessKey"])]
    [TableIndex("IX_ProcessInstance_Tenant_State_DefinitionKey", ["TenantRegistryId", "StateId", "DefinitionKey"])]
    [TableIndex("UX_ProcessInstance_Tenant_DedupKey", ["TenantRegistryId", "DedupKey"], Unique = true)]
    public class ProcessInstance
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
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment("The BPMN process id the instance runs.")]
        [Key(3)]
        public string DefinitionKey { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The approved version of the definition the instance was started on, matching ProcessDefinitionVersion.Id.")]
        [Key(4)]
        public int DefinitionVersionId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment("What the instance is about, such as a case id.")]
        [Key(5)]
        public string BusinessKey { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment(
            "Idempotency key for the start. Null engine instance id means the start was recorded but the engine has not yet confirmed it; a retry looks the instance up by business key before starting again.")]
        [Key(6)]
        public string DedupKey { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment("The id the process engine gave the instance. Null until the engine has confirmed the start.")]
        [Key(7)]
        public string EngineInstanceId { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment(
            "The user a manual start was made by, or the run-as account for a start made by a hook. Agent steps run as this user.")]
        [Key(8)]
        public string StartedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The Jube user the service tasks of the instance run as, copied from the definition version it was started on.")]
        [Key(9)]
        public string RunAsUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The hook that started the instance, matching ProcessHook.Id. Null for a manual start.")]
        [Key(10)]
        public int? HookId { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment(
            "The outbox event that started the instance, matching ProcessOutbox.Id. Null for a manual start.")]
        [Key(11)]
        public long? OutboxId { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(12)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "1 running, 2 completed, 3 terminated by the engine, 4 cancelled by a person. Refreshed from the engine when a completion policy is checked.")]
        [Key(13)]
        public short StateId { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the instance was seen to have ended.")]
        [Key(14)]
        public DateTime? EndedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment("Who cancelled the instance, when a person did.")]
        [Key(15)]
        public string EndedUser { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(2000)")]
        [Nullable]
        [ColumnComment("The reason given when a person cancelled the instance.")]
        [Key(16)]
        public string EndedNote { get; set; }

        [Column(Order = 18)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment(
            "The BPMN element id of the step the instance is at now, from the open task or the engine's open activity. Null before the first refresh.")]
        [Key(17)]
        public string CurrentStepKey { get; set; }

        [Column(Order = 19)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment(
            "The name of the step the instance is at now, as shown to people. Falls back to the element id when the diagram gives no name.")]
        [Key(18)]
        public string CurrentStepName { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "What the instance waits for: 1 a role (an unclaimed task for a candidate group), 2 a person (a claimed task), 3 a timer, 4 a message or reply, 5 nothing (the engine or a Jube step is working). Null before the first refresh.")]
        [Key(19)]
        public short? WaitingOnKindId { get; set; }

        [Column(Order = 21)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment("The role name for a role wait, the user name for a person wait, otherwise null.")]
        [Key(20)]
        public string WaitingOnName { get; set; }

        [Column(Order = 22)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the current wait began: the task created time, or the start of the open activity.")]
        [Key(21)]
        public DateTime? WaitingSince { get; set; }

        [Column(Order = 23)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the open task falls due, from the due period on the task in the diagram. Null when the step has no due period.")]
        [Key(22)]
        public DateTime? DueDate { get; set; }

        [Column(Order = 24)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("false")]
        [ColumnComment("True when the open task is past its DueDate at the last refresh.")]
        [Key(23)]
        public bool Overdue { get; set; }

        [Column(Order = 25)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("false")]
        [ColumnComment(
            "True when a step of the instance failed and has not been put right, taken from the step ledger at the last refresh.")]
        [Key(24)]
        public bool HasIncident { get; set; }

        [Column(Order = 26)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the instance last moved to a different step or a different wait. Falls back to CreatedDate when never changed.")]
        [Key(25)]
        public DateTime? LastChangeDate { get; set; }

        [Column(Order = 27)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment("The value of the process variable named outcome when the instance ended, otherwise null.")]
        [Key(26)]
        public string Outcome { get; set; }

        [Column(Order = 28)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the searchable columns were last refreshed from the engine. Show it as the as of time of any list built on them.")]
        [Key(27)]
        public DateTime? MirroredDate { get; set; }

        [Column(Order = 29)]
        [ColumnType("character varying(50)")]
        [Nullable]
        [ColumnComment(
            "How the instance was started: ui, api or ask-jooby by a person, or activation-rule when an Activation Rule match started it. Null for a start made by a hook, a binding or a demonstration seed.")]
        [Key(28)]
        public string StartedVia { get; set; }
    }
}