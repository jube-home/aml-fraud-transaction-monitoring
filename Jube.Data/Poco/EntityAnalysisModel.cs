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
using System.Collections.Generic;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The central configuration object: one entity analysis model, defining how a transaction payload is read, which caches and archives are enabled, what the response elevation limits are, and every switch that governs invocation. Almost every other configuration table in the system hangs from this one.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModel")]
    [ForeignKeyConstraint("FK_EntityAnalysisModel_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [ForeignKeyConstraint("FK_EntityAnalysisModel_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_EntityAnalysisModel_Guid", ["Guid"])]
    [TableIndex("IX_EntityAnalysisModel_ImportId", ["ImportId"])]
    [TableIndex("IX_EntityAnalysisModel_Name_Trgm", ["(lower(\"Name\")) gin_trgm_ops"], Method = "gin")]
    public class EntityAnalysisModel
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
        [ColumnType("text")]
        [Nullable]
        [Key(1)]
        public string Name { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(3)]
        public Guid Guid { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string EntryXPath { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string ReferenceDateXPath { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string CreatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string UpdatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string DeletedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(11)]
        public byte? Active { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(12)]
        public byte? Locked { get; set; }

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
        public string EntryName { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(15)]
        public string ReferenceDateName { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [Key(16)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(17)]
        public int? CacheFetchLimit { get; set; }

        [Column(Order = 48)]
        [ColumnType("text")]
        [Nullable]
        [Key(18)]
        public char? CacheTtlInterval { get; set; }

        [Column(Order = 49)]
        [ColumnType("integer")]
        [Nullable]
        [Key(19)]
        public int? CacheTtlIntervalValue { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Where the transaction's reference date comes from. 1=Body, read from the payload at ReferenceDateXPath; 3=Now, the time of invocation, in which case ReferenceDateXPath is not used.")]
        [Key(20)]
        public byte? ReferenceDatePayloadLocationTypeId { get; set; }

        [Column(Order = 20)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(21)]
        public double? MaxResponseElevation { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [Key(22)]
        public char? MaxResponseElevationInterval { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [Nullable]
        [Key(23)]
        public int? MaxResponseElevationValue { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [Key(24)]
        public int? MaxResponseElevationThreshold { get; set; }

        [Column(Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [Key(25)]
        public char? MaxActivationWatcherInterval { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [Key(26)]
        public int? MaxActivationWatcherValue { get; set; }

        [Column(Order = 26)]
        [ColumnType("integer")]
        [Nullable]
        [Key(27)]
        public int? MaxActivationWatcherThreshold { get; set; }

        [Column(Order = 27)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(28)]
        public double? ActivationWatcherSample { get; set; }

        [Column(Order = 29)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(30)]
        public byte? EnableCache { get; set; }

        [Column(Order = 31)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(31)]
        public byte? EnableTtlCounter { get; set; }

        [Column(Order = 32)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(32)]
        public byte? EnableSanctionCache { get; set; }

        [Column(Order = 30)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(33)]
        public byte? EnableRdbmsArchive { get; set; }

        [Column(Order = 35)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(34)]
        public byte? EnableActivationWatcher { get; set; }

        [Column(Order = 36)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(35)]
        public byte? EnableResponseElevationLimit { get; set; }

        [Column(Order = 34)]
        [ColumnType("integer")]
        [Nullable]
        [Key(36)]
        public int? Version { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(37)]
        public IEnumerable<EntityAnalysisModelVersion> EntityAnalysisModelVersion { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(38)]
        public IEnumerable<EntityAnalysisModelAbstractionCalculation>
            EntityAnalysisModelAbstractionCalculation { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(39)]
        public IEnumerable<EntityAnalysisModelAbstractionRule> EntityAnalysisModelAbstractionRule { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(40)]
        public IEnumerable<EntityAnalysisModelActivationRule> EntityAnalysisModelActivationRule { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(41)]
        public IEnumerable<EntityAnalysisModelHttpAdaptation> EntityAnalysisModelHttpAdaptation { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(70)]
        public IEnumerable<EntityAnalysisModelGraphRecall> EntityAnalysisModelGraphRecall { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(71)]
        public IEnumerable<EntityAnalysisModelSvirfd> EntityAnalysisModelSvirfd { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "EntityAnalysisModelGuid", CanBeNull = true)]
        [Key(42)]
        public IEnumerable<EntityAnalysisModelDictionary> EntityAnalysisModelDictionary { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(43)]
        public IEnumerable<EntityAnalysisModelGatewayRule> EntityAnalysisModelGatewayRule { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(44)]
        public IEnumerable<EntityAnalysisModelInlineFunction> EntityAnalysisModelInlineFunction { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(45)]
        public IEnumerable<EntityAnalysisModelInlineScript> EntityAnalysisModelInlineScript { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "EntityAnalysisModelGuid", CanBeNull = true)]
        [Key(46)]
        public IEnumerable<EntityAnalysisModelList> EntityAnalysisModelList { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(47)]
        public IEnumerable<EntityAnalysisModelRequestXpath> EntityAnalysisModelRequestXpath { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(48)]
        public IEnumerable<EntityAnalysisModelSanction> EntityAnalysisModelSanction { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(49)]
        public IEnumerable<EntityAnalysisModelTtlCounter> EntityAnalysisModelTtlCounter { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(50)]
        public IEnumerable<EntityAnalysisModelTag> EntityAnalysisModelTag { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(69)]
        public IEnumerable<EntityAnalysisModelResponseElevationRange> EntityAnalysisModelResponseElevationRange
        {
            get;
            set;
        }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(75)]
        public IEnumerable<EntityAnalysisModelReleaseHook> EntityAnalysisModelReleaseHook { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(51)]
        public IEnumerable<ExhaustiveSearchInstance> ExhaustiveSearchInstance { get; set; }

        [Association(ThisKey = "Id", OtherKey = "EntityAnalysisModelId", CanBeNull = true)]
        [Key(52)]
        public IEnumerable<CaseWorkflow> CaseWorkflow { get; set; }

        [Association(ThisKey = "TenantRegistryId", OtherKey = "Id", CanBeNull = true)]
        [Key(53)]
        public TenantRegistry TenantRegistry { get; set; }

        [Column(Order = 37)]
        [ColumnType("integer")]
        [Nullable]
        [Key(56)]
        public int? ImportId { get; set; }

        [Column(Order = 38)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(57)]
        public byte? EnableImplicitAsync { get; set; }

        [Column(Order = 39)]
        [ColumnType("integer")]
        [Nullable]
        [Key(58)]
        public int? ImplicitAsyncTimeoutMilliseconds { get; set; }

        [Column(Order = 40)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(59)]
        public byte? EnableTrace { get; set; }

        [Column(Order = 45)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(60)]
        public byte? EnableLogsInfo { get; set; }

        [Column(Order = 41)]
        [ColumnType("integer")]
        [Nullable]
        [Key(61)]
        public int? LogsWarnThresholdMilliseconds { get; set; }

        [Column(Order = 42)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(62)]
        public byte? EnableLogsInResponse { get; set; }

        [Column(Order = 43)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(63)]
        public byte? EnableSampling { get; set; }

        [Column(Order = 44)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(64)]
        public double? SamplePercentage { get; set; }

        [Column(Order = 46)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(65)]
        public byte? EnableLogsWarnThreshold { get; set; }

        [Column(Order = 47)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(66)]
        public byte? EnableLogs { get; set; }

        [Column(Order = 50)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Switch for the request payload document: 1 parses every request into a Newtonsoft JObject that is held on the payload and available to inline scripts, 0 reads only the configured request XPaths in a single streaming pass and builds the JObject only if something asks for it. 0 is faster but only applies while every request XPath, the entry XPath and the reference date XPath are simple dotted or indexed paths; otherwise the model parses as if the switch were 1. Null is treated as 1.")]
        [Key(72)]
        public byte? EnablePayloadJObject { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "EntityAnalysisModelGuid", CanBeNull = true)]
        [Key(67)]
        public IEnumerable<EntityAnalysisModelOverride> EntityAnalysisModelOverride { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "EntityAnalysisModelGuid", CanBeNull = true)]
        [Key(68)]
        public IEnumerable<EntityAnalysisModelActivationRuleOverride> EntityAnalysisModelActivationRuleOverride
        {
            get;
            set;
        }

        [Column(Order = 51)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Model is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(73)]
        public string Description { get; set; }

        [Column(Order = 52)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "The format of the request body and of the response the model answers with: 1 is JSON, 2 is XML. The request paths of the model are JSONPath for 1 and XPath for 2. Everything inside the engine remains JSON for either. Null is treated as 1.")]
        [Key(74)]
        public byte? EntryPayloadLocationTypeId { get; set; }

        [Column(Order = 53)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The number of approvals each kind of record of this Model needs before a change to it takes effect, as a JSON object keyed by the approval kind id with a value from 0 to 10, for example {\"3\":2,\"22\":0}. 0 means a change of that kind is approved as it is saved. A kind that is not named takes the ApprovalsRequired setting of the platform. The value is part of the Model, so changing it is itself a change to the Model that waits for approval, and only the approved value is used. Null when no kind departs from the platform setting.")]
        [Key(76)]
        public string ApprovalRequirements { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 28)]
        [ColumnType("smallint")]
        [Nullable]
        [IgnoreMember]
        public byte? PromoteActivationArchive { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 33)]
        [ColumnType("smallint")]
        [Nullable]
        [IgnoreMember]
        public byte? EnableActivationArchive { get; set; }
    }
}