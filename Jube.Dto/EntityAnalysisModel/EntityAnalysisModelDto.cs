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

using Jube.Dto.EntityAnalysisModelDictionary;
using Jube.Dto.EntityAnalysisModelList;
using Jube.Dto.EntityAnalysisModelAbstractionCalculation;
using Jube.Dto.EntityAnalysisModelAbstractionRule;
using Jube.Dto.EntityAnalysisModelActivationRule;
using Jube.Dto.EntityAnalysisModelGatewayRule;
using Jube.Dto.Repository.EntityAnalysisModelGraphRecall;
using Jube.Dto.Repository.EntityAnalysisModelSvirfd;
using Jube.Dto.EntityAnalysisModelHttpAdaptation;
using Jube.Dto.EntityAnalysisModelInlineFunction;
using Jube.Dto.EntityAnalysisModelInlineScript;
using Jube.Dto.EntityAnalysisModelReprocessingRule;
using Jube.Dto.EntityAnalysisModelRequestXPath;
using Jube.Dto.EntityAnalysisModelSanction;
using Jube.Dto.EntityAnalysisModelResponseElevationRange;
using Jube.Dto.EntityAnalysisModelTag;
using Jube.Dto.Repository.EntityAnalysisModelReleaseHook;
using Jube.Dto.EntityAnalysisModelTtlCounter;
using Jube.Dto.ExhaustiveSearchInstance;
using Jube.Dto.Repository.CaseWorkflow;
using System.ComponentModel;
using Jube.Dto.Forms;
using Jube.Dto.Options;
using Jube.Dto.Interfaces;
using Jube.Dto.Wire;
using MessagePack;
using Jube.Dto.Repository.ModelApprovalProcess;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.EntityAnalysisModel
{
    [FormChild(typeof(EntityAnalysisModelRequestXPathDto), Label = "Request XPath", Hub = "References", Order = 10)]
    [FormChild(typeof(EntityAnalysisModelSvirfdDto), Label = "Svirfd", Hub = "Network", Order = 20)]
    [FormChild(typeof(EntityAnalysisModelInlineFunctionDto), Label = "Inline Functions", Hub = "References",
        Order = 30)]
    [FormChild(typeof(EntityAnalysisModelInlineScriptDto), Label = "Inline Scripts", Hub = "References", Order = 40)]
    [FormChild(typeof(EntityAnalysisModelListDto), Label = "Lists", Hub = "References", Order = 50)]
    [FormChild(typeof(EntityAnalysisModelDictionaryDto), Label = "Dictionary", Hub = "References", Order = 60)]
    [FormChild(typeof(EntityAnalysisModelGatewayRuleDto), Label = "Gateway Rules", Hub = "References", Order = 70)]
    [FormChild(typeof(EntityAnalysisModelSanctionDto), Label = "Sanctions", Hub = "References", Order = 80)]
    [FormChild(typeof(EntityAnalysisModelTtlCounterDto), Label = "TTL Counters", Hub = "Abstraction", Order = 90)]
    [FormChild(typeof(EntityAnalysisModelGraphRecallDto), Label = "Graph Recall", Hub = "Network", Order = 100)]
    [FormChild(typeof(EntityAnalysisModelAbstractionRuleDto), Label = "Abstraction Rules", Hub = "Abstraction",
        Order = 110)]
    [FormChild(typeof(EntityAnalysisModelAbstractionCalculationDto), Label = "Abstraction Calculation",
        Hub = "Abstraction", Order = 120)]
    [FormChild(typeof(ExhaustiveSearchInstanceDto), Label = "Exhaustive Adaptation", Hub = "Machine Learning",
        Order = 130)]
    [FormChild(typeof(EntityAnalysisModelHttpAdaptationDto), Label = "HTTP Adaptation", Hub = "Machine Learning",
        Order = 140)]
    [FormChild(typeof(EntityAnalysisModelActivationRuleDto), Label = "Activation Rules", Hub = "", Order = 150)]
    [FormChild(typeof(EntityAnalysisModelResponseElevationRangeDto), Label = "Response Elevation Ranges",
        Hub = "References", Order = 160)]
    [FormChild(typeof(EntityAnalysisModelReleaseHookDto), Label = "Release Hooks", Hub = "References", Order = 170)]
    [FormChild(typeof(EntityAnalysisModelTagDto), Label = "Tags", Hub = "References", Order = 180)]
    [FormChild(typeof(CaseWorkflowDto), Label = "Cases Workflows", Hub = "", Order = 190)]
    [FormChild(typeof(EntityAnalysisModelReprocessingRuleDto), Label = "Reprocessing", Hub = "Reprocessing",
        Order = 200)]
    [FormChild(typeof(ModelApprovalProcessDto), Label = "Approval processes", Hub = "", Order = 900)]
    [FormEndpoint("EntityAnalysisModel")]
    [FormApproval]
    [FormRoles]
    [FormKeys(Id = nameof(Id), NaturalKey = nameof(Name))]
    [LockField(nameof(Locked))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Entry & Reference Date", Order = 20)]
    [FormGroup("Cache", Order = 30)]
    [FormGroup("Response Elevation Limit", Order = 40)]
    [FormGroup("Activation Watcher", Order = 50)]
    [FormGroup("Archiving & Counters", Order = 60)]
    [FormGroup("Implicit Async", Order = 70)]
    [FormGroup("Trace", Order = 75)]
    [FormGroup("Logs", Order = 76)]
    [FormGroup("Response Trace", Order = 77)]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class EntityAnalysisModelDto : IUpdated, IActivatable, ILockable, IGuidIdentified
    {
        [Description("Display name of the model. Unique within the tenant (case-insensitive).")]
        [FormField(Group = "Identity", Order = 10, Placeholder = "e.g. Card transaction fraud")]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(0)]
        public string? Name { get; init; }

        [Description(
            "Optional free-text description of what this Model is for, entered by the user and shown to investigators. Returned to Ask Jooby tools. Up to 500 characters.")]
        [FormField(Group = "Identity", Order = 15, Widget = "textarea")]
        [Key(48)]
        public string? Description { get; set; }

        [Description("Name of the field, as extracted from the HTTP POST body, that represents the entry " +
                     "identifier (for example a transaction identifier).")]
        [FormField(Group = "Entry & Reference Date", Order = 10, Placeholder = "TxnId")]
        [Key(1)]
        public string? EntryName { get; init; }

        [Description(
            "JSONPath (JSON payload format) or XPath (XML payload format) specifying the location of the entry identifier in the HTTP POST body.")]
        [FormField(Group = "Entry & Reference Date", Order = 20, Placeholder = "$.TxnId", Label = "Entry path")]
        [Key(2)]
        public string? EntryXPath { get; init; }

        [Description("Format of the HTTP POST body the model receives and of the response it answers with: JSON or " +
                     "XML. The entry, reference date and request paths of the model are JSONPath for JSON and " +
                     "XPath for XML. Everything inside the engine remains JSON for either format.")]
        [FormField(Group = "Entry & Reference Date", Order = 5, Widget = "radio", Label = "Payload format")]
        [NewDefault((byte)1)]
        [Options(typeof(PayloadFormat))]
        [Key(3)]
        public byte EntryPayloadLocationTypeId { get; set; }

        [Description("Name of the field, as extracted from the HTTP POST body or from the current server time, " +
                     "that represents the reference date (for example a transaction date/time).")]
        [FormField(Group = "Entry & Reference Date", Order = 30, Placeholder = "TxnDate")]
        [Key(4)]
        public string? ReferenceDateName { get; init; }

        [Description("Where the reference date is read from: Body (extracted via Reference Date XPath) or Now " +
                     "(the server's current UTC time).")]
        [FormField(Group = "Entry & Reference Date", Order = 40, Widget = "radio")]
        [NewDefault((byte)1)]
        [Options(typeof(ReferenceDateLocation))]
        [Key(5)]
        public byte ReferenceDatePayloadLocationTypeId { get; set; }

        [Description(
            "JSONPath (JSON payload format) or XPath (XML payload format) specifying the location of the reference date in the HTTP POST body. Required " +
            "unless Reference Date Payload Location is Now.")]
        [FormField(Group = "Entry & Reference Date", Order = 50, Placeholder = "$.TxnDateTime",
            Label = "Reference date path")]
        [VisibleWhen(nameof(ReferenceDatePayloadLocationTypeId), (byte)1)]
        [RequiredWhen(nameof(ReferenceDatePayloadLocationTypeId), (byte)1)]
        [Key(6)]
        public string? ReferenceDateXPath { get; set; }

        [Description("When true, entry data backing Abstraction Rules is stored in the cache.")]
        [FormField(Group = "Cache", Order = 10, Widget = "switch")]
        [NewDefault(false)]
        [Key(7)]
        public bool EnableCache { get; init; }

        [Description("Maximum number of records returned from the cache per entry lookup, to bound the cost of " +
                     "very active entities.")]
        [FormField(Group = "Cache", Order = 20, Widget = "number")]
        [NewDefault(100)]
        [Key(8)]
        public int CacheFetchLimit { get; set; }

        [Description("Unit of Cache TTL Interval Value: Seconds, Minutes, Hours or Days.")]
        [FormField(Group = "Cache", Order = 30, Widget = "radio")]
        [NewDefault('h')]
        [Options(typeof(IntervalUnit), IntervalUnit.Second, IntervalUnit.Minute, IntervalUnit.Hour, IntervalUnit.Day)]
        [Key(9)]
        [MessagePackFormatter(typeof(CharAsStringFormatter))]
        public char CacheTtlInterval { get; set; }

        [Description("Offset, in Cache TTL Interval units, before the current reference date at which cached " +
                     "entries are eligible for deletion.")]
        [FormField(Group = "Cache", Order = 40, Widget = "number")]
        [NewDefault(3)]
        [Key(10)]
        public int CacheTtlIntervalValue { get; init; }

        [Description("When true, Sanction search results are served from a time-limited cache instead of " +
                     "recomputing the Levenshtein distance search on every request.")]
        [FormField(Group = "Cache", Order = 50, Widget = "switch")]
        [NewDefault(false)]
        [Key(11)]
        public bool EnableSanctionCache { get; init; }

        [Description("The maximum response elevation allowed in the response payload for this model; a rule " +
                     "specifying a higher value is clipped to this maximum.")]
        [FormField(Group = "Response Elevation Limit", Order = 10, Widget = "number")]
        [NewDefault(10.0)]
        [Key(12)]
        public double MaxResponseElevation { get; init; }

        [Description("When true, the number of transactions given a response elevation within a rolling period " +
                     "is capped on each engine instance; once the threshold is reached, the activations of further " +
                     "transactions are withheld and their response elevation is zero.")]
        [FormField(Group = "Response Elevation Limit", Order = 20, Widget = "switch")]
        [NewDefault(false)]
        [Key(13)]
        public bool EnableResponseElevationLimit { get; init; }

        [Description("Unit of the response elevation limit's rolling period: Seconds, Minutes, Hours or Days.")]
        [FormField(Group = "Response Elevation Limit", Order = 30, Widget = "radio")]
        [VisibleWhen(nameof(EnableResponseElevationLimit), true)]
        [RequiredWhen(nameof(EnableResponseElevationLimit), true)]
        [NewDefault('d')]
        [Options(typeof(IntervalUnit), IntervalUnit.Second, IntervalUnit.Minute, IntervalUnit.Hour, IntervalUnit.Day)]
        [Key(14)]
        [MessagePackFormatter(typeof(CharAsStringFormatter))]
        public char MaxResponseElevationInterval { get; init; }

        [Description("Length, in Max Response Elevation Interval units, of the rolling period over which " +
                     "elevations are counted.")]
        [FormField(Group = "Response Elevation Limit", Order = 40, Widget = "number")]
        [VisibleWhen(nameof(EnableResponseElevationLimit), true)]
        [RequiredWhen(nameof(EnableResponseElevationLimit), true)]
        [NewDefault(1)]
        [Key(15)]
        public int MaxResponseElevationValue { get; init; }

        [Description("Maximum number of transactions that may be given a response elevation within the rolling " +
                     "period; zero withholds every transaction.")]
        [FormField(Group = "Response Elevation Limit", Order = 50, Widget = "number")]
        [VisibleWhen(nameof(EnableResponseElevationLimit), true)]
        [RequiredWhen(nameof(EnableResponseElevationLimit), true)]
        [NewDefault(100)]
        [Key(16)]
        public int MaxResponseElevationThreshold { get; init; }

        [Description("When true, activations for this model are streamed to the Activation Watcher, subject to " +
                     "the sample rate and the rolling-period threshold below.")]
        [FormField(Group = "Activation Watcher", Order = 10, Widget = "switch")]
        [NewDefault(false)]
        [Key(17)]
        public bool EnableActivationWatcher { get; set; }

        [Description("Unit of the Activation Watcher's rolling period: Seconds, Minutes, Hours or Days.")]
        [FormField(Group = "Activation Watcher", Order = 20, Widget = "radio")]
        [VisibleWhen(nameof(EnableActivationWatcher), true)]
        [RequiredWhen(nameof(EnableActivationWatcher), true)]
        [NewDefault('d')]
        [Options(typeof(IntervalUnit), IntervalUnit.Second, IntervalUnit.Minute, IntervalUnit.Hour, IntervalUnit.Day)]
        [Key(18)]
        [MessagePackFormatter(typeof(CharAsStringFormatter))]
        public char MaxActivationWatcherInterval { get; set; }

        [Description("Length, in Max Activation Watcher Interval units, of the rolling period over which " +
                     "activations sent to the Activation Watcher are counted.")]
        [FormField(Group = "Activation Watcher", Order = 30, Widget = "number")]
        [VisibleWhen(nameof(EnableActivationWatcher), true)]
        [RequiredWhen(nameof(EnableActivationWatcher), true)]
        [NewDefault(1)]
        [Key(19)]
        public int MaxActivationWatcherValue { get; set; }

        [Description("Maximum number of activations streamed to the Activation Watcher within the rolling " +
                     "period before further activations are withheld from the stream.")]
        [FormField(Group = "Activation Watcher", Order = 40, Widget = "number")]
        [VisibleWhen(nameof(EnableActivationWatcher), true)]
        [RequiredWhen(nameof(EnableActivationWatcher), true)]
        [NewDefault(100)]
        [Key(20)]
        public int MaxActivationWatcherThreshold { get; set; }

        [Description("Proportion (0 to 1) of activations randomly sampled for the Activation Watcher's " +
                     "streaming overview of risk.")]
        [FormField(Group = "Activation Watcher", Order = 50, Widget = "percent")]
        [VisibleWhen(nameof(EnableActivationWatcher), true)]
        [RequiredWhen(nameof(EnableActivationWatcher), true)]
        [NewDefault(1.0)]
        [Key(21)]
        public double ActivationWatcherSample { get; set; }

        [Description("When true, model activity is retained as TTL Counter entries in the cache, backing TTL " +
                     "Counter rules.")]
        [FormField(Group = "Archiving & Counters", Order = 10, Widget = "switch")]
        [NewDefault(false)]
        [Key(22)]
        public bool EnableTtlCounter { get; init; }

        [Description("When true, model activity is archived to the RDBMS archive tables in Postgres.")]
        [FormField(Group = "Archiving & Counters", Order = 20, Widget = "switch", Label = "Enable RDBMS archive")]
        [NewDefault(false)]
        [Key(23)]
        public bool EnableRdbmsArchive { get; init; }

        [Description("When true, a synchronous transaction invocation waits inline for the model to finish " +
                     "processing, up to the configured timeout, before falling back to the same response shape " +
                     "populated with whatever has been computed so far. The caller can then poll the callback " +
                     "endpoint (/api/invoke/EntityAnalysisModel/Callback/{guid}) for the completed result.")]
        [FormField(Group = "Implicit Async", Order = 10, Widget = "switch")]
        [NewDefault(false)]
        [Key(26)]
        public bool EnableImplicitAsync { get; set; }

        [Description("Number of milliseconds a synchronous invocation waits inline before falling back to an " +
                     "in-progress snapshot of the response, when Implicit Async is enabled.")]
        [FormField(Group = "Implicit Async", Order = 20, Widget = "number")]
        [VisibleWhen(nameof(EnableImplicitAsync), true)]
        [RequiredWhen(nameof(EnableImplicitAsync), true)]
        [NewDefault(5000)]
        [Key(27)]
        public int ImplicitAsyncTimeoutMilliseconds { get; set; }

        [Description("When true, invocation responses for this model echo the full per-stage and per-rule " +
                     "performance breakdown (Stages) into the direct HTTP response, in addition to the " +
                     "always-present task wrapper stats. This breakdown is always captured to the Archive " +
                     "payload regardless of this switch -- Enable Response Trace only controls whether the " +
                     "already-captured detail is also returned directly, since it can be large for models with " +
                     "many rules.")]
        [FormField(Group = "Response Trace", Order = 10, Widget = "switch")]
        [NewDefault(false)]
        [Key(28)]
        public bool EnableTrace { get; set; }

        [Description("Master switch for this model's invocation log capture -- Enable Logs: Info and Enable " +
                     "Logs: Warn Threshold below (and anything added under this group in future) only capture " +
                     "when this is also on. Turning it off disables both immediately without losing their own " +
                     "settings underneath, so it doubles as a single, unambiguous kill switch. This does not " +
                     "affect log4net's own INFO logging, which remains controlled separately by the logging " +
                     "configuration.")]
        [FormField(Group = "Logs", Order = 5, Widget = "switch")]
        [NewDefault(false)]
        [Key(29)]
        public bool EnableLogs { get; set; }

        [Description("Captures the same step-by-step trace normally only visible via log4net INFO logging into a " +
                     "logs array on the invocation payload instead, for a sampled subset of invocations (see " +
                     "Enable Sampling/Sample Percentage below) -- lets full step-by-step detail run continuously " +
                     "in production at a small fraction of its normal disk/CPU/payload-size cost. Independent of " +
                     "Enable Logs: Warn Threshold below -- the two are separate monitors, not mutually exclusive " +
                     "levels of one switch, and can be on together, individually, or not at all. Each captured " +
                     "entry records which of the two caused it (CapturedByInfoSampling/CapturedByWarnThreshold), " +
                     "so a trace point captured by both at once is still reportable as either. This does not " +
                     "affect log4net's own INFO logging, which remains controlled separately by the logging " +
                     "configuration.")]
        [FormField(Group = "Logs", Order = 10, Widget = "switch")]
        [VisibleWhen(nameof(EnableLogs), true)]
        [NewDefault(false)]
        [Key(30)]
        public bool EnableLogsInfo { get; set; }

        [Description("When true, only a random sample of invocations actually have Enable Logs: Info's trace " +
                     "points captured (see Sample Percentage) rather than every one -- lets Info-level detail " +
                     "run continuously in production at a small fraction of its normal disk/CPU/payload-size " +
                     "cost. Has no effect on Enable Logs: Warn Threshold, which always evaluates every " +
                     "invocation regardless of this switch, since sampling it would risk missing the very " +
                     "breaches it exists to catch.")]
        [FormField(Group = "Logs", Order = 15, Widget = "switch")]
        [VisibleWhen(nameof(EnableLogsInfo), true)]
        [NewDefault(false)]
        [Key(31)]
        public bool EnableSampling { get; set; }

        [Description("Percentage of invocations captured at Info level when Enable Sampling is on, e.g. 0.02 " +
                     "means roughly 1 in 5000 invocations. Also gates the always-on Response Time Pipeline and " +
                     "Task Performance Counter capture for this model, so a report can correlate sampled logs " +
                     "with the timing/memory data captured for the same invocations. Sampling volume is itself " +
                     "an important performance signal, reported independently via the jube.engine.logs.info.count " +
                     "metric.")]
        [FormField(Group = "Logs", Order = 16, Widget = "slider")]
        [VisibleWhen(nameof(EnableSampling), true)]
        [RequiredWhen(nameof(EnableSampling), true)]
        [NewDefault(100)]
        [Key(32)]
        public double SamplePercentage { get; set; }

        [Description("Captures a trace point into the same logs array as Enable Logs: Info, but only when the " +
                     "gap since the previous captured entry exceeds Warn Threshold Milliseconds below -- an " +
                     "always-on anomaly watch (every invocation, never sampled) rather than a representative " +
                     "sample. Independent of Enable Logs: Info above -- the two are separate monitors that can " +
                     "be on together, individually, or not at all.")]
        [FormField(Group = "Logs", Order = 18, Widget = "switch")]
        [VisibleWhen(nameof(EnableLogs), true)]
        [NewDefault(false)]
        [Key(33)]
        public bool EnableLogsWarnThreshold { get; set; }

        [Description("Milliseconds a trace point's gap since the last captured entry must exceed to be " +
                     "captured, when Enable Logs: Warn Threshold is on.")]
        [FormField(Group = "Logs", Order = 20, Widget = "number")]
        [VisibleWhen(nameof(EnableLogsWarnThreshold), true)]
        [RequiredWhen(nameof(EnableLogsWarnThreshold), true)]
        [NewDefault(250)]
        [Key(34)]
        public int LogsWarnThresholdMilliseconds { get; set; }

        [Description("When true, invocation responses for this model include the captured logs array, in " +
                     "addition to it always being included in the Archive payload whenever either Enable Logs: " +
                     "Info or Enable Logs: Warn Threshold is on. Has no effect when both are off, since nothing " +
                     "is ever captured to include.")]
        [FormField(Group = "Logs", Order = 30, Widget = "switch")]
        [VisibleWhen(nameof(EnableLogs), true)]
        [NewDefault(false)]
        [Key(35)]
        public bool EnableLogsInResponse { get; set; }

        [Description("When true, the model participates in transaction invocation and rule synchronisation.")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [NewDefault(false)]
        [Key(36)]
        public bool Active { get; set; }

        [Description("Server-assigned globally unique identifier that addresses this model's transaction " +
                     "invocation endpoint (/api/invoke/EntityAnalysisModel/{guid}). Read-only.")]
        [FormField(Group = "Identity", Order = 20, ReadOnly = true, Widget = "guid")]
        [Key(37)]
        public Guid Guid { get; set; }

        [Description("When true, the model is locked and cannot be edited or deleted.")]
        [FormField(Group = "Identity", Order = 40, Widget = "switch")]
        [NewDefault(false)]
        [Key(38)]
        public bool Locked { get; set; }

        [Description("Server-assigned row identifier. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(39)]
        public int Id { get; set; }

        [Description("User who created this model. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true)]
        [Key(40)]
        public string? CreatedUser { get; set; }

        [Description("Timestamp (UTC) this model was created. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true, Widget = "date")]
        [Key(41)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("User who last updated this model. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true)]
        [Key(42)]
        public string? UpdatedUser { get; set; }

        [Description("Timestamp (UTC) this model was last updated. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true, Widget = "date")]
        [Key(43)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned optimistic-concurrency version number, incremented on every update. " +
                     "Read-only.")]
        [FormField(Group = "Audit", Order = 60, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(44)]
        public int Version { get; set; }

        [Description("User who deleted this model, if soft-deleted. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 70, ReadOnly = true)]
        [Key(45)]
        public string? DeletedUser { get; set; }

        [Description("Timestamp (UTC) this model was soft-deleted, if applicable. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 80, ReadOnly = true, Widget = "date")]
        [Key(46)]
        public DateTimeOffset? DeletedDate { get; set; }

        [Description("The number of approvals each kind of record of this model needs before a change to it " +
                     "takes effect. A kind that is not listed takes the platform setting ApprovalsRequired. " +
                     "Changing the list is a change to the model, so it waits for approval like any other and " +
                     "only the approved list is used. A number cannot be lowered while changes of that kind are " +
                     "awaiting approval on the model. Null on an update leaves the list as it is; an empty list " +
                     "returns every kind to the platform setting.")]
        [Key(49)]
        public List<EntityAnalysisModelApprovalRequirementDto>? ApprovalRequirements { get; set; }
    }
}