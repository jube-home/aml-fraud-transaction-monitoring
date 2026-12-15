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
        "One row for each process engine external task a Jube worker has picked up, written before the step runs and finished before the engine is told. It is what makes a step run once: when the engine redelivers a task whose lock expired, the stored outcome is replayed to the engine instead of repeating the step's side effects.")]
    [PrimaryKeyConstraint("PK_ProcessStepLedger")]
    [TableIndex("IX_ProcessStepLedger_FinishedDate", ["FinishedDate"], Predicate = "\"FinishedDate\" IS NOT NULL")]
    [TableIndex("IX_ProcessStepLedger_TenantRegistryId_ProcessInstanceId", ["TenantRegistryId", "ProcessInstanceId"])]
    [TableIndex("UX_ProcessStepLedger_Tenant_ExternalTask", ["TenantRegistryId", "ExternalTaskId"], Unique = true)]
    public class ProcessStepLedger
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
        [ColumnComment("The id the process engine gave the external task.")]
        [Key(2)]
        public string ExternalTaskId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment("The external task topic, which names the step the worker runs.")]
        [Key(3)]
        public string Topic { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment("The id the process engine gave the instance the task belongs to.")]
        [Key(4)]
        public string ProcessInstanceId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment("The BPMN process id of the instance.")]
        [Key(5)]
        public string DefinitionKey { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The BPMN activity id of the step in the definition.")]
        [Key(6)]
        public string ActivityId { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment("The business key of the instance, such as the case id.")]
        [Key(7)]
        public string BusinessKey { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "1 running, 2 completed, 3 ended with a modelled BPMN error, 4 failed and may be retried. A task found still running when it is redelivered has an unknown outcome and is failed for a person to decide.")]
        [Key(8)]
        public short StatusId { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("How many times the task has been delivered to a worker.")]
        [Key(9)]
        public int Attempts { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "JSON object of the variables the step returned to the process, before they were prefixed with the activity id.")]
        [Key(10)]
        public string ResultJson { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment(
            "The BPMN error code raised, or a short failure code; never error text from the engine or the database.")]
        [Key(11)]
        public string ErrorCode { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("A short account of the outcome, for a person reading the ledger.")]
        [Key(12)]
        public string Message { get; set; }

        [Column(Order = 14)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment("The worker that picked the task up.")]
        [Key(13)]
        public string WorkerId { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the worker began the step (UTC).")]
        [Key(14)]
        public DateTime StartedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the step finished with an outcome (UTC). Null while it is running.")]
        [Key(15)]
        public DateTime? FinishedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the engine accepted the outcome. Null with a finished outcome means the engine has not yet been told, and the next delivery of the task reports it.")]
        [Key(16)]
        public DateTime? AcknowledgedDate { get; set; }
    }
}