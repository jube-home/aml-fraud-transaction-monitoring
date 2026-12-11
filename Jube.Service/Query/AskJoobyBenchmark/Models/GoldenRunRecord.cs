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

using System.Collections.Generic;

namespace Jube.Service.Query.AskJoobyBenchmark.Models
{
    public sealed class GoldenRunRecord
    {
        public string AskId { get; set; } = string.Empty;

        public string CapabilityId { get; set; } = string.Empty;

        public string Area { get; set; } = string.Empty;

        public string Mode { get; set; } = string.Empty;

        public string RagBuild { get; set; } = string.Empty;

        public string? SettingsStamp { get; set; }

        public string StopReason { get; set; } = string.Empty;

        public List<GoldenToolCallRecord> ToolCalls { get; set; } = [];

        public int RagSearches { get; set; }

        public int Delegations { get; set; }

        public int ModelCalls { get; set; }

        public long InputTokens { get; set; }

        public long OutputTokens { get; set; }

        public bool PlanWritten { get; set; }

        public string RoutingStage { get; set; } = string.Empty;

        public string RoutedAgentType { get; set; } = string.Empty;

        public List<string> AgentTypes { get; set; } = [];

        public List<string> DriftEvents { get; set; } = [];

        public string HealthLevel { get; set; } = string.Empty;

        public string HealthEffort { get; set; } = string.Empty;

        public string PeakHealthLevel { get; set; } = string.Empty;

        public string PeakHealthEffort { get; set; } = string.Empty;

        public long DurationMs { get; set; }

        public string AnswerExcerpt { get; set; } = string.Empty;

        public bool Passed { get; set; }

        public List<GoldenFailure> FailureKinds { get; set; } = [];

        public List<string> Failures { get; set; } = [];

        public int? ConversationId { get; set; }

        public int? RootRunId { get; set; }
    }
}
