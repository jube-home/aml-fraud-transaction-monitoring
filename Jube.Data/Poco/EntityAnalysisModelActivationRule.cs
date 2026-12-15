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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "An activation rule: the rule that decides whether a transaction is acted on, carrying the response elevation it raises, the case it opens, the counter it increments, the notification it sends and the override and bypass behaviour around it. The running counts of evaluations and activations are kept on the row.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelActivationRule")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelActivationRule_EntityAnalysisModelId_Enti", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [ForeignKeyConstraint("FK_EntityAnalysisModelActivationRule_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelActivationRule_CaseWorkflowGuid", ["CaseWorkflowGuid"])]
    [TableIndex("IX_EntityAnalysisModelActivationRule_CaseWorkflowStatusGuid", ["CaseWorkflowStatusGuid"])]
    [TableIndex("IX_EntityAnalysisModelActivationRule_EntityAnalysisModelGuidTtl",
        ["EntityAnalysisModelGuidTtlCounter"])]
    [TableIndex("IX_EntityAnalysisModelActivationRule_EntityAnalysisModelId_Dele",
        ["EntityAnalysisModelId", "Deleted"])]
    [TableIndex("IX_EntityAnalysisModelActivationRule_EntityAnalysisModelTtlCoun",
        ["EntityAnalysisModelTtlCounterGuid"])]
    [TableIndex("IX_EntityAnalysisModelActivationRule_Guid", ["Guid"])]
    [TableIndex("IX_EntityAnalysisModelActivationRule_ImportId", ["ImportId"])]
    public class EntityAnalysisModelActivationRule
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
        [Nullable]
        [Key(1)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string BuilderRuleScript { get; set; }

        [Column(Order = 4)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(3)]
        public string Json { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The integer response elevation level this rule raises when it matches. It must fall in an active EntityAnalysisModelResponseElevationRange of the model for the elevation to be sent out. Was a floating point number before ranges were introduced; existing values were rounded and given a range each.")]
        [Key(6)]
        public int? ResponseElevation { get; set; }

        [Column(Order = 52)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(7)]
        public Guid CaseWorkflowGuid { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(8)]
        public int? EnableCaseWorkflow { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(9)]
        public byte? Active { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(10)]
        public int? Version { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(12)]
        public byte? Deleted { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(13)]
        public string DeletedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? InheritedId { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(16)]
        public byte? Locked { get; set; }

        [Column(Order = 49)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(17)]
        public Guid EntityAnalysisModelTtlCounterGuid { get; set; }

        [Column(Order = 50)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(18)]
        public Guid EntityAnalysisModelGuidTtlCounter { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.")]
        [Key(19)]
        public byte? ResponsePayload { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(20)]
        public byte? EnableTtlCounter { get; set; }

        [Column(Order = 19)]
        [ColumnType("text")]
        [Nullable]
        [Key(21)]
        public string ResponseElevationContent { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(22)]
        public byte? SendToActivationWatcher { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [Key(23)]
        public string ResponseElevationForeColor { get; set; }

        [Column(Order = 22)]
        [ColumnType("text")]
        [Nullable]
        [Key(24)]
        public string ResponseElevationBackColor { get; set; }

        [Column(Order = 51)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(25)]
        public Guid CaseWorkflowStatusGuid { get; set; }

        [Column(Order = 23)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(26)]
        public double? ActivationSample { get; set; }

        [Column(Order = 24)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(27)]
        public long? ActivationCounter { get; set; }

        [Column(Order = 25)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(28)]
        public DateTime? ActivationCounterDate { get; set; }

        [Column(Order = 26)]
        [ColumnType("text")]
        [Nullable]
        [Key(29)]
        public string ResponseElevationRedirect { get; set; }

        [Column(Order = 27)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.")]
        [Key(31)]
        public byte? ReportTable { get; set; }

        [Column(Order = 28)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(32)]
        public byte? EnableNotification { get; set; }

        [Column(Order = 29)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.")]
        [Key(33)]
        public byte? NotificationTypeId { get; set; }

        [Column(Order = 30)]
        [ColumnType("text")]
        [Nullable]
        [Key(34)]
        public string NotificationDestination { get; set; }

        [Column(Order = 31)]
        [ColumnType("text")]
        [Nullable]
        [Key(35)]
        public string NotificationSubject { get; set; }

        [Column(Order = 32)]
        [ColumnType("text")]
        [Nullable]
        [Key(36)]
        public string NotificationBody { get; set; }

        [Column(Order = 33)]
        [ColumnType("text")]
        [Nullable]
        [Key(37)]
        public string CoderRuleScript { get; set; }

        [Column(Order = 34)]
        [ColumnType("text")]
        [Nullable]
        [Key(38)]
        public byte? RuleScriptTypeId { get; set; }

        [Column(Order = 35)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(39)]
        public byte? EnableResponseElevation { get; set; }

        [Column(Order = 36)]
        [ColumnType("text")]
        [Nullable]
        [Key(40)]
        public string CaseKey { get; set; }

        [Column(Order = 37)]
        [ColumnType("text")]
        [Nullable]
        [Key(41)]
        public string ResponseElevationKey { get; set; }

        [Column(Order = 38)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(42)]
        public byte? EnableBypass { get; set; }

        [Column(Order = 39)]
        [ColumnType("text")]
        [Nullable]
        [Key(43)]
        public char? BypassSuspendInterval { get; set; }

        [Column(Order = 40)]
        [ColumnType("integer")]
        [Nullable]
        [Key(44)]
        public int? BypassSuspendValue { get; set; }

        [Column(Order = 41)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(45)]
        public double? BypassSuspendSample { get; set; }

        [Column(Order = 42)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(46)]
        public byte? Visible { get; set; }

        [Column(Order = 43)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(47)]
        public byte? EnableReprocessing { get; set; }

        [Column(Order = 44)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(48)]
        public byte? EnableOverride { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = true)]
        [Key(49)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Association(ThisKey = "CaseWorkflowStatusGuid", OtherKey = "Guid", CanBeNull = true)]
        [Key(50)]
        public CaseWorkflowStatus CaseWorkflowStatus { get; set; }

        [Column(Order = 45)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(51)]
        public Guid Guid { get; set; }

        [Column(Order = 47)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(52)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 48)]
        [ColumnType("text")]
        [Nullable]
        [Key(53)]
        public string UpdatedUser { get; set; }

        [Column(Order = 46)]
        [ColumnType("integer")]
        [Nullable]
        [Key(54)]
        public int? ImportId { get; set; }

        [Column(Order = 53)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(55)]
        public double? Priority { get; set; }

        [Column(Order = 54)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(56)]
        public long? EvaluationCounter { get; set; }

        [Column(Order = 55)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(57)]
        public byte? Compiled { get; set; }

        [Column(Order = 56)]
        [ColumnType("text")]
        [Nullable]
        [Key(58)]
        public string CompileError { get; set; }

        [Column(Order = 57)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(59)]
        public long? ForcedActivationCounter { get; set; }

        [Column(Order = 58)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(60)]
        public byte? EnableForce { get; set; }

        [Column(Order = 59)]
        [ColumnType("text")]
        [Nullable]
        [Key(61)]
        public string OverrideKey { get; set; }

        [Column(Order = 60)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Flag (1 true, 0 false). When true the rule is evaluated and every match is recorded in the archive under shadowActivation, but the match has no effect: no response elevation, case, hold, notification, webhook, TTL counter increment, activation watcher entry or rule chaining.")]
        [Key(62)]
        public byte? Shadow { get; set; }

        [Column(Order = 61)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Activation Rule is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(63)]
        public string Description { get; set; }

        [Column(Order = 62)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Flag (1 true, 0 false). When true a match of the rule queues an Activation rule matched process event that starts the process named by ProcessDefinitionKey. The process has no case. A shadow rule never starts a process.")]
        [Key(64)]
        public byte? EnableProcess { get; set; }

        [Column(Order = 63)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment(
            "The definition key of the approved BPMN process started when the rule matches. Required when EnableProcess is true.")]
        [Key(65)]
        public string ProcessDefinitionKey { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 64)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "Guid of the EntityAnalysisModelResponseElevationRange the upgrade from version 1 carried this rule's notification onto. While it is null and EnableNotification is 1 the rule still sends its own notification on each activation, as version 1 did; once set, the range sends it and the rule does not, so the two never both send. Null for every rule made in version 2.")]
        [Key(66)]
        public Guid? NotificationCarriedToRangeGuid { get; set; }
    }
}