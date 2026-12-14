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
    public class AskJoobyBenchmarkInstanceAskResultDto
    {
        [Description("The golden ask id.")]
        [Key(0)]
        public string? AskId { get; set; }

        [Description("The text of the ask.")]
        [Key(1)]
        public string? Ask { get; set; }

        [Description("The capability the ask exercises.")]
        [Key(2)]
        public string? CapabilityId { get; set; }

        [Description("The capability area, by number.")]
        [Key(3)]
        public int AreaId { get; set; }

        [Description("Which repeat of the ask this row is.")]
        [Key(4)]
        public int Repeat { get; set; }

        [Description("True when the ask passed the golden judgement.")]
        [Key(5)]
        public bool Passed { get; set; }

        [Description(
            "0 None, 1 RateLimited, 2 Timeout, 3 Transport, 4 ProviderRejected, 5 BudgetStop, 6 Cancelled. A non zero value means the row is not data.")]
        [Key(6)]
        public int ErrorKindId { get; set; }

        [Description("The error kind in the language of the reader.")]
        [Key(7)]
        public string? ErrorKind { get; set; }

        [Description("The reason the turn stopped.")]
        [Key(8)]
        public string? StopReason { get; set; }

        [Description("The tools the ask is expected to call.")]
        [Key(9)]
        public List<string> ExpectedTools { get; set; } = [];

        [Description("How many of the expected tools were called.")]
        [Key(10)]
        public int ExpectedToolsCalled { get; set; }

        [Description("How many tool calls were made.")]
        [Key(11)]
        public int ToolCalls { get; set; }

        [Description("How many tool calls failed.")]
        [Key(12)]
        public int FailedToolCalls { get; set; }

        [Description("How many write or delete tools were called that the ask does not expect.")]
        [Key(13)]
        public int UnexpectedWriteCalls { get; set; }

        [Description("How many documentation searches were made.")]
        [Key(14)]
        public int RagSearches { get; set; }

        [Description("How many delegations were made.")]
        [Key(15)]
        public int Delegations { get; set; }

        [Description("How many model calls were made.")]
        [Key(16)]
        public int ModelCalls { get; set; }

        [Description("The tool call budget of the ask.")]
        [Key(17)]
        public int MaxToolCalls { get; set; }

        [Description("The model call budget of the ask.")]
        [Key(18)]
        public int MaxModelCalls { get; set; }

        [Description("Input tokens spent on the ask.")]
        [Key(19)]
        public long InputTokens { get; set; }

        [Description("Output tokens spent on the ask.")]
        [Key(20)]
        public long OutputTokens { get; set; }

        [Description("How long the ask took, in milliseconds.")]
        [Key(21)]
        public long DurationMs { get; set; }

        [Description("The agent the ask was routed to.")]
        [Key(22)]
        public string? RoutedAgentType { get; set; }

        [Description("The agent the ask is expected to be routed to, when it has one.")]
        [Key(23)]
        public string? ExpectedRoute { get; set; }

        [Description("True when the route was the expected one. Null when the ask has no expected route.")]
        [Key(24)]
        public bool? RouteMatched { get; set; }

        [Description("Why the ask failed, in the language of the reader.")]
        [Key(25)]
        public List<string> Failures { get; set; } = [];

        [Description("The start of the answer.")]
        [Key(26)]
        public string? AnswerExcerpt { get; set; }

        [Description("The conversation the ask was run in, for drill down in conversation search.")]
        [Key(27)]
        public int? ConversationId { get; set; }
    }
}