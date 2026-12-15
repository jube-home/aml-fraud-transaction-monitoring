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
        [Description("The top level agent run of the run.")]
        [Key(0)]
        public int RootRunId { get; set; }

        [Description("The user who asked.")]
        [Key(1)]
        public string? CreatedUser { get; set; }

        [Description("When the run started, in UTC.")]
        [Key(2)]
        public DateTime? CreatedDate { get; set; }

        [Description("When the run last did anything, in UTC: the newest model call, tool call or run start.")]
        [Key(3)]
        public DateTime? LastActivityDate { get; set; }

        [Description("The first 200 characters of the question. Nothing of the answer is returned in the list.")]
        [Key(4)]
        public string Ask { get; set; } = string.Empty;

        [Description("The agent the question was routed to.")]
        [Key(5)]
        public string? Agent { get; set; }

        [Description("How the question was routed: Pattern, Embedding, Continuity, Model, Default or NoCandidates.")]
        [Key(6)]
        public string? RoutingStage { get; set; }

        [Description(
            "The state of the run as an integer: 1 Live, 2 Completed, 3 WrappedUp, 4 Stopped, 5 Failed, 6 Abandoned.")]
        [Key(7)]
        public int StateId { get; set; }

        [Description("The id of the reason the run stopped, or null while it is live.")]
        [Key(8)]
        public int? StopReasonId { get; set; }

        [Description("The name of the reason the run stopped.")]
        [Key(9)]
        public string? StopReason { get; set; }

        [Description("How long the run took, in milliseconds.")]
        [Key(10)]
        public long? DurationMs { get; set; }

        [Description("Input tokens across every model call of the run.")]
        [Key(11)]
        public long InputTokens { get; set; }

        [Description("Output tokens across every model call of the run.")]
        [Key(12)]
        public long OutputTokens { get; set; }

        [Description("Cached input tokens across every model call of the run.")]
        [Key(13)]
        public long CachedInputTokens { get; set; }

        [Description("The total cost recorded for the run.")]
        [Key(14)]
        public double? Cost { get; set; }

        [Description("How many specialists the run sent out.")]
        [Key(15)]
        public int Agents { get; set; }

        [Description("How many tool calls the whole run made.")]
        [Key(16)]
        public int ToolCalls { get; set; }

        [Description("How many model calls the whole run made.")]
        [Key(17)]
        public int ModelCalls { get; set; }

        [Description("How many steps the final plan had, or 0 when no plan was written.")]
        [Key(18)]
        public int PlanSteps { get; set; }

        [Description("How many of those steps were handed to a specialist.")]
        [Key(19)]
        public int PlanStepsDelegated { get; set; }

        [Description(
            "How many specialists were sent out that the plan did not name, or that repeated an earlier task.")]
        [Key(20)]
        public int OffPlan { get; set; }

        [Description("The health badges raised for the run.")]
        [Key(21)]
        public List<string> Health { get; set; } = [];

        [Description("The fingerprint of the settings the run ran under.")]
        [Key(22)]
        public string? SettingsStamp { get; set; }

        [Description("When someone asked for the run to be stopped, in UTC, or null when nobody has.")]
        [Key(23)]
        public DateTime? StopRequestedDate { get; set; }

        [Description("OnTrack, Watching or OffTrack: how well the run is going, or went at its end.")]
        [Key(24)]
        public string HealthLevel { get; set; } = "OnTrack";

        [Description("Proportionate, Heavy or Extreme: how proportionate the effort of the run is, or was.")]
        [Key(25)]
        public string HealthEffort { get; set; } = "Proportionate";

        [Description("The worst level the run reached at any point while it ran.")]
        [Key(26)]
        public string PeakHealthLevel { get; set; } = "OnTrack";

        [Description("The heaviest effort the run reached at any point while it ran.")]
        [Key(27)]
        public string PeakHealthEffort { get; set; } = "Proportionate";

        [Description("The process instance whose agent step started the run, or null when a person asked in the chat.")]
        [Key(28)]
        public long? ProcessInstanceId { get; set; }

        [Description(
            "The fingerprint of the prompt additions the tenant had in force when the run started, or null when it had none.")]
        [Key(29)]
        public string? PromptAdditionsHash { get; set; }

        [Description("The conversation the run is a turn of.")]
        [Key(30)]
        public int? ConversationId { get; set; }

        [Description(
            "Milliseconds spent in model calls, summed over every run of the turn. Specialists that ran at the same time are each counted, so the sum can exceed the duration.")]
        [Key(31)]
        public long ModelMs { get; set; }

        [Description(
            "Milliseconds spent in tool calls, summed over every run of the turn, leaving out the calls that send out a specialist because their time is the specialist's own.")]
        [Key(32)]
        public long ToolMs { get; set; }

        [Description("Milliseconds from the start of the first model call to its first output.")]
        [Key(33)]
        public long? FirstChunkMs { get; set; }

        [Description("The tool whose single call took longest, leaving out the calls that send out a specialist.")]
        [Key(34)]
        public string? SlowestTool { get; set; }

        [Description("How long that slowest call took, in milliseconds.")]
        [Key(35)]
        public long? SlowestToolMs { get; set; }

        [Description("How many tool calls of the turn failed.")]
        [Key(36)]
        public int FailedToolCalls { get; set; }

        [Description(
            "How many tool calls repeated an earlier call of the same run with the same tool and identical arguments.")]
        [Key(37)]
        public int RepeatedToolCalls { get; set; }

        [Description("How many times a guard refused something on the conversation while the turn ran.")]
        [Key(38)]
        public int GuardRejections { get; set; }

        [Description(
            "The verdict of the validation pass on whether the answer addressed the request: Yes, Partial or No. Null when no verdict was recorded.")]
        [Key(39)]
        public string? Verdict { get; set; }

        [Description("True when the person who asked marked the answer as not what was asked.")]
        [Key(40)]
        public bool Flagged { get; set; }

        [Description("The earlier turn this turn continued, when it was started by Continue.")]
        [Key(41)]
        public int? ResumeFromRunId { get; set; }

        [Description("True when the conversation was summarised during this turn because it had grown long.")]
        [Key(42)]
        public bool Compacted { get; set; }

        [Description(
            "True when the settings stamp or the prompt additions of this turn differ from those of the turn before it in the conversation. Set only when the turns of one conversation are listed together.")]
        [Key(43)]
        public bool SettingsChanged { get; set; }
    }
}