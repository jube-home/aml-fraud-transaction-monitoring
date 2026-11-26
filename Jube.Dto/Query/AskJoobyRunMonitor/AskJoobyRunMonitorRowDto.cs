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
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.AskJoobyRunMonitor
{
    [MessagePackObject]
    public class AskJoobyRunMonitorRowDto
    {
        [Description("The top level run of the turn.")]
        [Key(0)]
        public int RootRunId { get; set; }

        [Description("The tenant the turn ran in.")]
        [Key(1)]
        public int? TenantRegistryId { get; set; }

        [Description("The name of that tenant, shown to a landlord only.")]
        [Key(2)]
        public string? TenantName { get; set; }

        [Description("The user who asked.")]
        [Key(3)]
        public string? CreatedUser { get; set; }

        [Description("When the turn started, in UTC.")]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }

        [Description("When the turn last did anything, in UTC: the newest model call, tool call or run start.")]
        [Key(5)]
        public DateTime? LastActivityDate { get; set; }

        [Description("The first 200 characters of the question. Nothing of the answer is returned in the list.")]
        [Key(6)]
        public string Ask { get; set; } = string.Empty;

        [Description("The agent the question was routed to.")]
        [Key(7)]
        public string? Agent { get; set; }

        [Description("How the question was routed: Pattern, Embedding, Continuity, Model, Default or NoCandidates.")]
        [Key(8)]
        public string? RoutingStage { get; set; }

        [Description("The state of the turn as an integer: 1 Live, 2 Completed, 3 WrappedUp, 4 Stopped, 5 Failed, 6 Abandoned.")]
        [Key(9)]
        public int StateId { get; set; }

        [Description("The id of the reason the turn stopped, or null while it is live.")]
        [Key(10)]
        public int? StopReasonId { get; set; }

        [Description("The name of the reason the turn stopped.")]
        [Key(11)]
        public string? StopReason { get; set; }

        [Description("How long the turn took, in milliseconds.")]
        [Key(12)]
        public long? DurationMs { get; set; }

        [Description("Input tokens across every model call of the turn.")]
        [Key(13)]
        public long InputTokens { get; set; }

        [Description("Output tokens across every model call of the turn.")]
        [Key(14)]
        public long OutputTokens { get; set; }

        [Description("Cached input tokens across every model call of the turn.")]
        [Key(15)]
        public long CachedInputTokens { get; set; }

        [Description("The total cost recorded for the turn.")]
        [Key(16)]
        public double? Cost { get; set; }

        [Description("How many specialists the turn sent out.")]
        [Key(17)]
        public int Agents { get; set; }

        [Description("How many tool calls the whole turn made.")]
        [Key(18)]
        public int ToolCalls { get; set; }

        [Description("How many model calls the whole turn made.")]
        [Key(19)]
        public int ModelCalls { get; set; }

        [Description("How many steps the final plan had, or 0 when no plan was written.")]
        [Key(20)]
        public int PlanSteps { get; set; }

        [Description("How many of those steps were handed to a specialist.")]
        [Key(21)]
        public int PlanStepsDelegated { get; set; }

        [Description("How many specialists were sent out that the plan did not name, or that repeated an earlier task.")]
        [Key(22)]
        public int OffPlan { get; set; }

        [Description("The health badges raised for the turn.")]
        [Key(23)]
        public List<string> Health { get; set; } = [];

        [Description("The fingerprint of the settings the turn ran under.")]
        [Key(24)]
        public string? SettingsStamp { get; set; }

        [Description("When someone asked for the turn to be stopped, in UTC, or null when nobody has.")]
        [Key(25)]
        public DateTime? StopRequestedDate { get; set; }

        [Description("OnTrack, Watching or OffTrack: how well the turn is going, or went at its end.")]
        [Key(26)]
        public string HealthLevel { get; set; } = "OnTrack";

        [Description("Proportionate, Heavy or Extreme: how proportionate the effort of the turn is, or was.")]
        [Key(27)]
        public string HealthEffort { get; set; } = "Proportionate";

        [Description("The worst level the turn reached at any point while it ran.")]
        [Key(28)]
        public string PeakHealthLevel { get; set; } = "OnTrack";

        [Description("The heaviest effort the turn reached at any point while it ran.")]
        [Key(29)]
        public string PeakHealthEffort { get; set; } = "Proportionate";

        [Description("The process instance whose agent step started the turn, or null when a person asked in the chat.")]
        [Key(30)]
        public long? ProcessInstanceId { get; set; }

        [Description("The fingerprint of the prompt additions the tenant had in force when the turn started, or null when it had none.")]
        [Key(31)]
        public string? PromptAdditionsHash { get; set; }
    }
}
