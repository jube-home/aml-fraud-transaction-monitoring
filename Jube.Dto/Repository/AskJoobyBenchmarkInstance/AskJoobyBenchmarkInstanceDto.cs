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

namespace Jube.Dto.Repository.AskJoobyBenchmarkInstance
{
    [MessagePackObject]
    public class AskJoobyBenchmarkInstanceDto
    {
        [Description("The public identity of the run.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("The guid of the model profile the run belongs to.")]
        [Key(1)]
        public Guid ProfileGuid { get; set; }

        [Description("The name of the model profile at the time of the request.")]
        [Key(2)]
        public string? ProfileName { get; set; }

        [Description("1 Compatibility, 2 Benchmark.")]
        [Key(3)]
        public int KindId { get; set; }

        [Description("1 Pending, 2 Running, 3 Succeeded, 4 Failed, 5 Cancelled.")]
        [Key(4)]
        public int StatusId { get; set; }

        [Description("True when a stop has been asked for and the run has not yet stopped.")]
        [Key(5)]
        public bool CancelRequested { get; set; }

        [Description("The share of the run completed, from 0 to 1.")]
        [Key(6)]
        public double Progress { get; set; }

        [Description(
            "Why the run ended: 1 Completed, 2 BudgetExhausted, 3 Cancelled, 4 EndpointUnavailable, 5 Stale, 6 Shutdown, 7 Failed. Null while it is active.")]
        [Key(7)]
        public int? StopCauseId { get; set; }

        [Description("The stop cause in the language of the reader.")]
        [Key(8)]
        public string? StopCause { get; set; }

        [Description("The reason a failed run failed, as a number. Never provider or database text.")]
        [Key(9)]
        public int? ErrorCodeId { get; set; }

        [Description("The error code in the language of the reader. Never provider or database text.")]
        [Key(10)]
        public string? Error { get; set; }

        [Description("The model name used, copied from the profile when the run was requested.")]
        [Key(11)]
        public string? Model { get; set; }

        [Description("The host and port of the endpoint, without path, query or credentials.")]
        [Key(12)]
        public string? EndpointHost { get; set; }

        [Description("The thinking dialect used.")]
        [Key(13)]
        public int ThinkingDialectId { get; set; }

        [Description("True when reasoning was asked for.")]
        [Key(14)]
        public bool EnableThinking { get; set; }

        [Description("The reasoning effort asked for.")]
        [Key(15)]
        public int ThinkingEffort { get; set; }

        [Description("How many times each ask was run.")]
        [Key(16)]
        public int Repeats { get; set; }

        [Description("The capability areas run. Empty means every area.")]
        [Key(17)]
        public List<int> AreaIds { get; set; } = [];

        [Description("The most asks the run was allowed to execute.")]
        [Key(18)]
        public int MaxAsks { get; set; }

        [Description("The most tokens the run was allowed to spend.")]
        [Key(19)]
        public long MaxTokens { get; set; }

        [Description("How many asks the run set out to execute.")]
        [Key(20)]
        public int AsksTotal { get; set; }

        [Description("How many asks have been executed.")]
        [Key(21)]
        public int AsksDone { get; set; }

        [Description("How many executed asks passed.")]
        [Key(22)]
        public int AsksPassed { get; set; }

        [Description("How many executed asks ended in a provider error and are not counted as data.")]
        [Key(23)]
        public int AsksErrored { get; set; }

        [Description("How many probes the run set out to execute.")]
        [Key(24)]
        public int ProbesTotal { get; set; }

        [Description("How many probes passed.")]
        [Key(25)]
        public int ProbesPassed { get; set; }

        [Description("How many probes passed with a warning.")]
        [Key(26)]
        public int ProbesWarned { get; set; }

        [Description("How many probes failed or errored.")]
        [Key(27)]
        public int ProbesFailed { get; set; }

        [Description("Input tokens spent so far.")]
        [Key(28)]
        public long InputTokens { get; set; }

        [Description("Output tokens spent so far.")]
        [Key(29)]
        public long OutputTokens { get; set; }

        [Description("The SHA-256 of the golden ask corpus used, so runs on the same corpus can be compared.")]
        [Key(30)]
        public string? CorpusHash { get; set; }

        [Description("The documentation build the retrieval ran against.")]
        [Key(31)]
        public string? RagBuild { get; set; }

        [Description("The stamp of the Ask Jooby settings the run used.")]
        [Key(32)]
        public string? SettingsStamp { get; set; }

        [Description("The landlord user who asked for the run.")]
        [Key(33)]
        public string? CreatedUser { get; set; }

        [Description("The user who confirmed that prompts are sent to the endpoint.")]
        [Key(34)]
        public string? EgressConfirmedUser { get; set; }

        [Description("When the confirmation was given.")]
        [Key(35)]
        public DateTimeOffset? EgressConfirmedDate { get; set; }

        [Description("When the run was asked for.")]
        [Key(36)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("When a node began the run.")]
        [Key(37)]
        public DateTimeOffset? StartedDate { get; set; }

        [Description("When the run ended.")]
        [Key(38)]
        public DateTimeOffset? CompletedDate { get; set; }

        [Description("The last time the node running it reported progress.")]
        [Key(39)]
        public DateTimeOffset? HeartbeatDate { get; set; }

        [Description(
            "True when only the first model call of the run, the one that writes the plan, was asked to reason.")]
        [Key(40)]
        public bool PlanningCallThinking { get; set; }

        [Description("For a load sweep, the most requests held in flight at once; 0 otherwise.")]
        [Key(41)]
        public int LoadMaxConcurrency { get; set; }

        [Description("For a load sweep, the approximate prompt size of each request in tokens; 0 otherwise.")]
        [Key(42)]
        public int LoadPromptTokens { get; set; }
    }
}