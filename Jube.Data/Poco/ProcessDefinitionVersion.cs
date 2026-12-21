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
        "One uploaded revision of a definition and where it stands in maker-checker approval. Only a version that passed the deployment guard can be stored, and only an approved version is deployed to the engine. Approval covers the authority too: RunAsUser is the service account the process's service tasks act as, and RequiredPermissions are the permissions a user must hold to start it.")]
    [PrimaryKeyConstraint("PK_ProcessDefinitionVersion")]
    [ForeignKeyConstraint("FK_ProcessDefinitionVersion_ProcessDefinitionId_ProcessDefiniti", ["ProcessDefinitionId"],
        "ProcessDefinition", ["Id"])]
    [TableIndex("IX_ProcessDefinitionVersion_StatusId", ["StatusId"])]
    [TableIndex("UX_ProcessDefinitionVersion_Definition_Number", ["ProcessDefinitionId", "VersionNumber"],
        Unique = true, Predicate = "\"Deleted\" = 0")]
    public class ProcessDefinitionVersion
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
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The definition the version belongs to, matching ProcessDefinition.Id.")]
        [Key(1)]
        public int ProcessDefinitionId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The version number within the definition, starting at 1.")]
        [Key(2)]
        public int VersionNumber { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (ProcessDefinitionVersionStatus): 1 draft, 2 pending approval, 3 approved and deployed, 4 rejected, 5 retired when its definition was deleted, 6 superseded by a later approved version, 7 suspended because the stored document no longer passes the deployment guard or no longer matches the hash recorded at upload. A draft or rejected version can be replaced by uploading again; an approved version is never edited.")]
        [Key(3)]
        public byte StatusId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The BPMN or DMN document itself, as text.")]
        [Key(4)]
        public string Content { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment(
            "SHA-256 of Content as lower case hex. Approval and deployment re-inspect the stored bytes with the guard and refuse to continue unless the hash is unchanged, so the bytes approved are the bytes deployed.")]
        [Key(5)]
        public string ContentHash { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The version of the deployment guard that accepted this document at upload. Approval re-runs the current guard, so a document accepted by an older guard that the current one refuses cannot be approved.")]
        [Key(6)]
        public int GuardVersion { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many days the engine keeps the history of the instances of this version.")]
        [Key(7)]
        public int? HistoryTimeToLiveDays { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("JSON array of the external task topics the document uses, as reported by the guard.")]
        [Key(8)]
        public string TopicsJson { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("JSON array of the process ids the document calls, as reported by the guard.")]
        [Key(9)]
        public string CalledKeysJson { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("JSON array of the decision ids the document refers to, as reported by the guard.")]
        [Key(10)]
        public string DecisionKeysJson { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The Jube user the process's service tasks run as, fixed at submission and covered by approval. Null for a decision table.")]
        [Key(11)]
        public string RunAsUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "JSON array of PermissionSpecification ids a user must hold all of to start the process or see its instances, in the same way an agent definition lists the permissions it requires.")]
        [Key(12)]
        public string RequiredPermissionsJson { get; set; }

        [Column(Order = 14)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who submitted the version for approval.")]
        [Key(13)]
        public string SubmittedUser { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the version was submitted for approval (UTC).")]
        [Key(14)]
        public DateTime? SubmittedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who approved or rejected the version.")]
        [Key(15)]
        public string DecidedUser { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the version was approved or rejected (UTC). Null while it is undecided.")]
        [Key(16)]
        public DateTime? DecidedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("character varying(1000)")]
        [Nullable]
        [ColumnComment("The reason given for a rejection.")]
        [Key(17)]
        public string DecisionReason { get; set; }

        [Column(Order = 19)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment("The engine's id for the deployment made when the version was approved. Null until deployed.")]
        [Key(18)]
        public string DeploymentId { get; set; }

        [Column(Order = 20)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The id the process engine gave the deployed definition. Null until deployed.")]
        [Key(19)]
        public string EngineDefinitionId { get; set; }

        [Column(Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the version was deployed to the engine (UTC). Null until deployed.")]
        [Key(20)]
        public DateTime? DeployedDate { get; set; }

        [Column(Order = 22)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the version was retired because its definition was deleted (UTC). Null for a version that has not been retired.")]
        [Key(21)]
        public DateTime? RetiredDate { get; set; }

        [Column(Order = 23)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(22)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 24)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(23)]
        public string CreatedUser { get; set; }

        [Column(Order = 25)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(24)]
        public byte Deleted { get; set; }

        [Column(Order = 26)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(25)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 27)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.")]
        [Key(26)]
        public string DeletedUser { get; set; }

        [Column(Order = 28)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(27)]
        public int? ImportId { get; set; }
    }
}