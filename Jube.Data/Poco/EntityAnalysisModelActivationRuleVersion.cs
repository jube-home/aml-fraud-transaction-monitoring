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
        "Audit history for EntityAnalysisModelActivationRule. On update the superseded EntityAnalysisModelActivationRule row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelActivationRuleId points back at the live row. See EntityAnalysisModelActivationRule for what the columns mean.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelActivationRuleVersion")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelActivationRuleVersion_EntityAnalysisModel",
        ["EntityAnalysisModelActivationRuleId"], "EntityAnalysisModelActivationRule", ["Id"])]
    public class EntityAnalysisModelActivationRuleVersion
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
        public int? EntityAnalysisModelActivationRuleId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string BuilderRuleScript { get; set; }

        [Column(Order = 5)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(4)]
        public string Json { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string Name { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? ResponseElevation { get; set; }

        [Column(Order = 9)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(8)]
        public Guid CaseWorkflowGuid { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(9)]
        public int? EnableCaseWorkflow { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(10)]
        public byte? Active { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? Version { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string CreatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(13)]
        public byte? Deleted { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string DeletedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [Key(15)]
        public int? InheritedId { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(16)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(17)]
        public byte? Locked { get; set; }

        [Column(Order = 19)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(18)]
        public Guid EntityAnalysisModelTtlCounterGuid { get; set; }

        [Column(Order = 20)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(19)]
        public Guid EntityAnalysisModelGuidTtlCounter { get; set; }

        [Column(Order = 21)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.")]
        [Key(20)]
        public byte? ResponsePayload { get; set; }

        [Column(Order = 22)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(21)]
        public byte? EnableTtlCounter { get; set; }

        [Column(Order = 23)]
        [ColumnType("text")]
        [Nullable]
        [Key(22)]
        public string ResponseElevationContent { get; set; }

        [Column(Order = 24)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(23)]
        public byte? SendToActivationWatcher { get; set; }

        [Column(Order = 25)]
        [ColumnType("text")]
        [Nullable]
        [Key(24)]
        public string ResponseElevationForeColor { get; set; }

        [Column(Order = 26)]
        [ColumnType("text")]
        [Nullable]
        [Key(25)]
        public string ResponseElevationBackColor { get; set; }

        [Column(Order = 27)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(26)]
        public Guid CaseWorkflowStatusGuid { get; set; }

        [Column(Order = 28)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(27)]
        public double? ActivationSample { get; set; }

        [Column(Order = 29)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(28)]
        public long? ActivationCounter { get; set; }

        [Column(Order = 30)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(29)]
        public DateTime? ActivationCounterDate { get; set; }

        [Column(Order = 31)]
        [ColumnType("text")]
        [Nullable]
        [Key(30)]
        public string ResponseElevationRedirect { get; set; }

        [Column(Order = 32)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.")]
        [Key(32)]
        public byte? ReportTable { get; set; }

        [Column(Order = 33)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(33)]
        public byte? EnableNotification { get; set; }

        [Column(Order = 34)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Channel the notification is dispatched on when notification is enabled. 1=Email, sent over SMTP; 2=SMS, sent over the Clickatell HTTP gateway. Only 1 selects email, so any other value is dispatched as SMS. NULL behaves as 1.")]
        [Key(34)]
        public byte? NotificationTypeId { get; set; }

        [Column(Order = 35)]
        [ColumnType("text")]
        [Nullable]
        [Key(35)]
        public string NotificationDestination { get; set; }

        [Column(Order = 36)]
        [ColumnType("text")]
        [Nullable]
        [Key(36)]
        public string NotificationSubject { get; set; }

        [Column(Order = 37)]
        [ColumnType("text")]
        [Nullable]
        [Key(37)]
        public string NotificationBody { get; set; }

        [Column(Order = 38)]
        [ColumnType("text")]
        [Nullable]
        [Key(38)]
        public string CoderRuleScript { get; set; }

        [Column(Order = 39)]
        [ColumnType("text")]
        [Nullable]
        [Key(39)]
        public byte? RuleScriptTypeId { get; set; }

        [Column(Order = 40)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(40)]
        public byte? EnableResponseElevation { get; set; }

        [Column(Order = 41)]
        [ColumnType("text")]
        [Nullable]
        [Key(41)]
        public string CaseKey { get; set; }

        [Column(Order = 42)]
        [ColumnType("text")]
        [Nullable]
        [Key(42)]
        public string ResponseElevationKey { get; set; }

        [Column(Order = 43)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(43)]
        public byte? EnableBypass { get; set; }

        [Column(Order = 44)]
        [ColumnType("text")]
        [Nullable]
        [Key(44)]
        public char? BypassSuspendInterval { get; set; }

        [Column(Order = 45)]
        [ColumnType("integer")]
        [Nullable]
        [Key(45)]
        public int? BypassSuspendValue { get; set; }

        [Column(Order = 46)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(46)]
        public double? BypassSuspendSample { get; set; }

        [Column(Order = 47)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(47)]
        public byte? Visible { get; set; }

        [Column(Order = 48)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(48)]
        public byte? EnableReprocessing { get; set; }

        [Column(Order = 49)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(49)]
        public byte? EnableOverride { get; set; }

        [Column(Order = 50)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(50)]
        public Guid Guid { get; set; }

        [Column(Order = 53)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(51)]
        public double? Priority { get; set; }

        [Column(Order = 54)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(52)]
        public long? EvaluationCounter { get; set; }

        [Column(Order = 55)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(53)]
        public byte? EnableForce { get; set; }

        [Column(Order = 56)]
        [ColumnType("text")]
        [Nullable]
        [Key(54)]
        public string OverrideKey { get; set; }

        [Column(Order = 57)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("Flag (1 true, 0 false). Version history of EntityAnalysisModelActivationRule.Shadow.")]
        [Key(55)]
        public byte? Shadow { get; set; }

        [Column(Order = 58)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Activation Rule carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelActivationRule.")]
        [Key(56)]
        public string Description { get; set; }

        [Column(Order = 59)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("Flag (1 true, 0 false). Version history of EntityAnalysisModelActivationRule.EnableProcess.")]
        [Key(57)]
        public byte? EnableProcess { get; set; }

        [Column(Order = 60)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment("Version history of EntityAnalysisModelActivationRule.ProcessDefinitionKey.")]
        [Key(58)]
        public string ProcessDefinitionKey { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 61)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Version history of EntityAnalysisModelActivationRule.NotificationCarriedToRangeGuid.")]
        [Key(59)]
        public Guid? NotificationCarriedToRangeGuid { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 51)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [IgnoreMember]
        public DateTime? UpdatedDate { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 52)]
        [ColumnType("text")]
        [Nullable]
        [IgnoreMember]
        public string UpdatedUser { get; set; }
    }
}