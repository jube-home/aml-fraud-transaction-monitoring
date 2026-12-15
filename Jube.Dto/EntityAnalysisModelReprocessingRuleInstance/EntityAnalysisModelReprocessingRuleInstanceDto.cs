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

using System.ComponentModel;
using Jube.Dto.Forms;
using Jube.Dto.Interfaces;
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.EntityAnalysisModelReprocessingRuleInstance
{
    [FormEndpoint("EntityAnalysisModelReprocessingRuleInstance",
        Operations = FormOperations.List | FormOperations.Read | FormOperations.Create | FormOperations.Delete)]
    [FormKeys(Id = nameof(Id), Parent = nameof(EntityAnalysisModelReprocessingRuleId))]
    [FormGroup("Status", Order = 10)]
    [FormGroup("Run record", Order = 15)]
    [FormGroup("Counts", Order = 20)]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class EntityAnalysisModelReprocessingRuleInstanceDto : IUpdated, ITreeChild
    {
        [Description("Identifier of the Reprocessing Rule this instance belongs to. Set from the parent " +
                     "Reprocessing Rule context; not user-editable.")]
        [Key(0)]
        public int EntityAnalysisModelReprocessingRuleId { get; set; }

        [Description("Lifecycle status of this reprocessing run: 0 = Not Allocated, 1 = Allocated, 2 = Initial " +
                     "Count, 3 = Processing, 4 = Completed, 5 = Failed. Server-assigned by the reprocessing engine; " +
                     "a value supplied by a client is ignored.")]
        [FormField(Group = "Status", Order = 10, ReadOnly = true, Widget = "select")]
        [Options(typeof(ReprocessingInstanceStatus))]
        [ListColumn(Order = 10, Title = "Status")]
        [Key(1)]
        public int StatusId { get; set; }

        [Description("Timestamp (UTC) the reprocessing engine started working this instance. Null until " +
                     "allocated. Server-assigned.")]
        [FormField(Group = "Status", Order = 30, ReadOnly = true, Widget = "date")]
        [ListColumn(Order = 30, Title = "Started Date")]
        [Key(2)]
        public DateTimeOffset? StartedDate { get; set; }

        [Description("Count of Archive records in the run's window before the sample and the rule. Server-assigned.")]
        [FormField(Group = "Counts", Order = 10, ReadOnly = true)]
        [ListColumn(Order = 60, Title = "Available Count")]
        [Key(3)]
        public long AvailableCount { get; set; }

        [Description("Count of Archive records drawn by the Reprocessing Rule's ReprocessingSample percentage before " +
                     "the rule is tested. Server-assigned.")]
        [FormField(Group = "Counts", Order = 20, ReadOnly = true)]
        [ListColumn(Order = 70, Title = "Sampled Count")]
        [Key(4)]
        public long SampledCount { get; set; }

        [Description("Count of sampled Archive records the rule matched. A matched record is rewritten only when its " +
                     "replay differs, see RewrittenCount. Server-assigned.")]
        [FormField(Group = "Counts", Order = 30, ReadOnly = true)]
        [ListColumn(Order = 80, Title = "Matched Count")]
        [Key(5)]
        public long MatchedCount { get; set; }

        [Description("Count of Archive records read so far, sampled or not. Server-assigned.")]
        [FormField(Group = "Counts", Order = 40, ReadOnly = true)]
        [ListColumn(Order = 90, Title = "Processed Count")]
        [Key(6)]
        public long ProcessedCount { get; set; }

        [Description("Timestamp (UTC) the reprocessing engine finished working this instance. Null until " +
                     "completed. Server-assigned.")]
        [FormField(Group = "Status", Order = 40, ReadOnly = true, Widget = "date")]
        [ListColumn(Order = 100, Title = "Completed Date")]
        [Key(7)]
        public DateTimeOffset? CompletedDate { get; set; }

        [Description(
            "Count of Archive records that could not be read, replayed or written and were left as they were. " +
            "Server-assigned.")]
        [FormField(Group = "Counts", Order = 50, ReadOnly = true)]
        [ListColumn(Order = 110, Title = "Error Count")]
        [Key(8)]
        public long ErrorCount { get; set; }

        [Description("The reference date of the Archive record the run has reached, beginning at the start of the " +
                     "window. Server-assigned.")]
        [FormField(Group = "Status", Order = 20, ReadOnly = true, Widget = "date")]
        [ListColumn(Order = 40, Title = "Reference Date")]
        [Key(9)]
        public DateTimeOffset? ReferenceDate { get; set; }

        [Description("Server-assigned row identifier. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(10)]
        public int Id { get; set; }

        [Description("User who requested this run. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true)]
        [Key(11)]
        public string? CreatedUser { get; set; }

        [Description("Timestamp (UTC) this run was requested. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true, Widget = "date")]
        [ListColumn(Order = 20, Title = "Created Date")]
        [Key(12)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("No backing column -- always null when read back (pre-existing quirk, see migration " +
                     "report). Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true)]
        [Key(13)]
        public string? UpdatedUser { get; set; }

        [Description("Timestamp (UTC) this row was last updated by the reprocessing engine's count/status " +
                     "reporting. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true, Widget = "date")]
        [Key(14)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("Server-assigned version number. Read-only.")]
        [FormField(Group = "Audit", Order = 60, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(15)]
        public int Version { get; set; }

        [Description("User who deleted this row, if soft-deleted. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 70, ReadOnly = true)]
        [Key(16)]
        public string? DeletedUser { get; set; }

        [Description("Timestamp (UTC) this row was soft-deleted, if applicable. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 80, ReadOnly = true, Widget = "date")]
        [Key(17)]
        public DateTimeOffset? DeletedDate { get; set; }

        [Description("Start of the window of archived reference dates the run read. Null when not recorded. " +
                     "Server-assigned; a copy taken when the engine claimed the run.")]
        [FormField(Group = "Run record", Order = 10, ReadOnly = true, Widget = "date")]
        [Key(18)]
        public DateTimeOffset? WindowFromDate { get; set; }

        [Description("End of the window of archived reference dates the run read. Null when not recorded. " +
                     "Server-assigned; a copy taken when the engine claimed the run.")]
        [FormField(Group = "Run record", Order = 20, ReadOnly = true, Widget = "date")]
        [Key(19)]
        public DateTimeOffset? WindowToDate { get; set; }

        [Description("Timestamp (UTC) at or before which an Archive record had to be created to be read by the run. " +
                     "Server-assigned; a copy taken when the engine claimed the run.")]
        [FormField(Group = "Run record", Order = 30, ReadOnly = true, Widget = "date")]
        [Key(20)]
        public DateTimeOffset? SnapshotDate { get; set; }

        [Description("Form of the rule the run used: 1 = Builder, 2 = Coder. Server-assigned; a copy taken when the " +
                     "engine claimed the run.")]
        [FormField(Group = "Run record", Order = 40, ReadOnly = true)]
        [Key(21)]
        public int? RuleScriptTypeId { get; set; }

        [Description(
            "The rule text the run tested each record against. Server-assigned; a copy taken when the engine " +
            "claimed the run.")]
        [FormField(Group = "Run record", Order = 50, ReadOnly = true)]
        [Key(22)]
        public string? RuleScript { get; set; }

        [Description("Percentage (0-100) of the records in the window drawn before the rule was tested. " +
                     "Server-assigned; a copy taken when the engine claimed the run.")]
        [FormField(Group = "Run record", Order = 60, ReadOnly = true)]
        [Key(23)]
        public double? ReprocessingSample { get; set; }

        [Description("Count of matched Archive records whose replay differed and were rewritten. Server-assigned.")]
        [FormField(Group = "Counts", Order = 60, ReadOnly = true)]
        [Key(24)]
        public long RewrittenCount { get; set; }

        [Description("Count of matched Archive records whose replay equalled the archived record. Server-assigned.")]
        [FormField(Group = "Counts", Order = 70, ReadOnly = true)]
        [Key(25)]
        public long UnchangedCount { get; set; }

        [Description("Count of matched Archive records left as they were because the replay matched no Gateway Rule. " +
                     "Server-assigned.")]
        [FormField(Group = "Counts", Order = 80, ReadOnly = true)]
        [Key(26)]
        public long NoGatewayMatchCount { get; set; }

        [Description("Count of matched Archive records where an abstraction kept its archived value or was computed " +
                     "over partial history. Server-assigned.")]
        [FormField(Group = "Counts", Order = 90, ReadOnly = true)]
        [Key(27)]
        public long PartialHistoryCount { get; set; }

        [Description(
            "Why a failed run failed: 1 = Unexpected error, 2 = Rule not loaded, 3 = Rule empty or unparsed, " +
            "4 = Rule not compiled, 5 = No Match function, 6 = Interval not valid. Null unless the run " +
            "failed. Server-assigned.")]
        [FormField(Group = "Status", Order = 50, ReadOnly = true, Widget = "select")]
        [Options(typeof(ReprocessingFailureCategory))]
        [Key(28)]
        public int? FailureCategoryId { get; set; }

        [Description("Sentence for FailureCategoryId in the caller's language. Null unless the run failed. " +
                     "Server-assigned.")]
        [FormField(Group = "Status", Order = 60, ReadOnly = true)]
        [Key(29)]
        public string? FailureReason { get; set; }
    }
}