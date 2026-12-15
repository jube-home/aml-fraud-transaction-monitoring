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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The record of every decision table evaluation made for a case, kept by Jube so that the engine does not have to keep it. Jube writes one row for each evaluation, a decision task inside a process or a standalone evaluation, with the inputs, the outputs and the rules that matched, and then deletes the engine's own history of the evaluation, because the engine history carries case values and cannot be found by case when a data subject asks for erasure. Erasing a case deletes its rows. Tenant scoped; read on the case page by anyone who can see the case.")]
    [PrimaryKeyConstraint("PK_ProcessDecisionLog")]
    [TableIndex("IX_ProcessDecisionLog_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_ProcessDecisionLog_EngineHistoryPending", ["Id"],
        Predicate = "\"EngineDecisionInstanceId\" IS NOT NULL AND \"EngineDeletedDate\" IS NULL")]
    [TableIndex("IX_ProcessDecisionLog_Tenant_Case", ["TenantRegistryId", "CaseId", "Id DESC"])]
    [TableIndex("IX_ProcessDecisionLog_Tenant_Instance", ["TenantRegistryId", "ProcessInstanceId"])]
    [TableIndex("UX_ProcessDecisionLog_Tenant_EngineDecisionInstance", ["TenantRegistryId", "EngineDecisionInstanceId"],
        Unique = true, Predicate = "\"EngineDecisionInstanceId\" IS NOT NULL")]
    public class ProcessDecisionLog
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
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The case the evaluation was about, taken from the business key of the process instance or supplied by the caller of a standalone evaluation. Empty only when the evaluation could not be tied to a case.")]
        [Key(2)]
        public int? CaseId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(400)")]
        [Nullable]
        [ColumnComment(
            "The key value of the case when the row was written, so that an erasure of the subject finds the row even when the case row itself is gone.")]
        [Key(3)]
        public string CaseKeyValue { get; set; }

        [Column(Order = 5)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The Jube process instance that made the evaluation. Empty for a standalone evaluation.")]
        [Key(4)]
        public long? ProcessInstanceId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment("The engine's own id of that process instance. Empty for a standalone evaluation.")]
        [Key(5)]
        public string EngineInstanceId { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment(
            "The id of the decision task in the diagram that made the evaluation. Empty for a standalone evaluation.")]
        [Key(6)]
        public string StepKey { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment("The key of the decision definition that was evaluated.")]
        [Key(7)]
        public string DecisionKey { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The version of the decision definition at the time of the evaluation, as the engine numbered it.")]
        [Key(8)]
        public int DefinitionVersion { get; set; }

        [Column(Order = 10)]
        [ColumnType("jsonb")]
        [NotNull]
        [ColumnComment("The inputs of the evaluation as a json array of clause name, type and value.")]
        [DataType(DataType.BinaryJson)]
        [Key(9)]
        public string InputsJson { get; set; }

        [Column(Order = 11)]
        [ColumnType("jsonb")]
        [NotNull]
        [ColumnComment("The outputs of the evaluation as a json array of rule id, variable name, type and value.")]
        [DataType(DataType.BinaryJson)]
        [Key(10)]
        public string OutputsJson { get; set; }

        [Column(Order = 12)]
        [ColumnType("jsonb")]
        [NotNull]
        [ColumnComment("The ids of the rules of the decision table that matched, as a json array of text.")]
        [DataType(DataType.BinaryJson)]
        [Key(11)]
        public string MatchedRuleIdsJson { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user the process ran as when the decision was evaluated.")]
        [Key(12)]
        public string EvaluatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the engine evaluated the decision, in UTC.")]
        [Key(13)]
        public DateTime EvaluatedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment(
            "The id of the engine's history record of this evaluation, which Jube deletes once the row is written. Also the key that stops one evaluation being recorded twice. Empty for a standalone evaluation that Jube made itself, because the engine does not return the id.")]
        [Key(14)]
        public string EngineDecisionInstanceId { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the engine's history record was deleted. Empty while the deletion is outstanding, which the process status page reports as a problem to act on.")]
        [Key(15)]
        public DateTime? EngineDeletedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many times the deletion of the engine's history record has been tried.")]
        [Key(16)]
        public int EngineDeleteAttempts { get; set; }

        [Column(Order = 18)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment(
            "Why the last attempt to delete the engine's history record failed, as a short code; never error text.")]
        [Key(17)]
        public string EngineDeleteReason { get; set; }

        [Column(Order = 19)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the deletion of the engine's history record was last tried, in UTC, which the back-off between attempts is measured from.")]
        [Key(18)]
        public DateTime? EngineDeleteLastAttemptDate { get; set; }

        [Column(Order = 20)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(19)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 21)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "1 when the row has been logically deleted; Jube never physically deletes it. Every query filters it. Only the erasure of a data subject, running as the purge role, removes rows physically.")]
        [Key(20)]
        public byte? Deleted { get; set; }

        [Column(Order = 22)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(21)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 23)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(22)]
        public string DeletedUser { get; set; }
    }
}