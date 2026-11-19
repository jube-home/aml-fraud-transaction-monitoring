/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Text;
using System.Text.Json;
using Jube.Data.Poco;

namespace Jube.Service.AskJoobyConversation
{
    internal static class AskJoobyChatAuditHealthSignals
    {
        private static readonly JsonSerializerOptions prettyJsonOptions = new() { WriteIndented = true };

        internal static string BuildMarkdownSection(
            IReadOnlyList<AskJoobyRun> runs,
            IReadOnlyList<AskJoobyToolCall> toolCalls,
            IReadOnlyList<AskJoobyModelCall> modelCalls,
            IReadOnlyList<AskJoobyRouting> routings,
            IReadOnlyList<AskJoobyAgentGuardRejection> agentGuardRejections)
        {
            var result = RunHealthEvaluator.Evaluate(runs, toolCalls, modelCalls, routings, agentGuardRejections);
            var sb = new StringBuilder();

            sb.AppendLine("## Health Signals");
            sb.AppendLine();

            sb.AppendLine("Rule-based checks over the data above -- no model call involved -- aimed at the " +
                          "kind of tool-calling and agent-hierarchy wiring problem that is easy to miss by eye " +
                          "but shows up as a pattern across many rows. Context size and compaction pressure " +
                          "are in the Context Efficiency section below instead. The same numbers are in " +
                          "`health.json` for tooling.");

            sb.AppendLine();

            var totalFlags = result.TotalFlags;

            sb.AppendLine(totalFlags == 0
                ? "**Overall**: no anomalies flagged by the checks below."
                : $"**Overall**: {totalFlags} signal(s) flagged across the checks below.");

            sb.AppendLine();

            AppendSignalGroup(sb, "Tool-call retry loops",
                "the same tool called repeatedly with identical arguments by the same run -- the clearest " +
                "sign of an agent chasing its own tail", result.RetryLoops);

            AppendSignalGroup(sb, "Handoff bounces",
                "a run whose agent type matches its grandparent run's agent type -- control bounced back up " +
                "the hierarchy to where it started, rather than making forward progress", result.HandoffBounces);

            AppendSignalGroup(sb, "Delegation fan-out",
                $"a single run spawning more than {RunHealthEvaluator.FanOutThreshold} child runs -- check for runaway delegation",
                result.FanOuts);

            sb.AppendLine($"- **Routing fallback rate**: {result.RoutingFallbackCount} of {result.RoutingTotal} " +
                          "routing decision(s) fell through to the Model or No-candidates tier rather than " +
                          "Pattern/Embedding/Continuity.");

            AppendSignalGroup(sb, "AgentGuard rejection clusters",
                $"a single rule firing {RunHealthEvaluator.GuardRejectionClusterThreshold} or more times -- worth checking " +
                "whether it is structurally blocking normal flow rather than catching rare abuse",
                result.GuardClusters);

            AppendSignalGroup(sb, "Effort without output",
                $"a run that made {RunHealthEvaluator.EffortfulModelCallThreshold} or more model calls but produced no Result",
                result.EffortWithoutOutput);

            AppendSignalGroup(sb, "Anomalous model finish reasons",
                "a model call that ended with Length (cut off by the token limit) or ContentFilter " +
                "(cut off by a safety filter) rather than Stop or ToolCalls -- a truncated completion is a " +
                "common cause of malformed tool-call arguments and the retries that follow",
                result.AnomalousFinishReasons);

            sb.AppendLine($"- **Max run depth**: {result.MaxRunDepth}.");
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();

            return sb.ToString();
        }

        internal static byte[] BuildHealthJson(
            IReadOnlyList<AskJoobyRun> runs,
            IReadOnlyList<AskJoobyToolCall> toolCalls,
            IReadOnlyList<AskJoobyModelCall> modelCalls,
            IReadOnlyList<AskJoobyRouting> routings,
            IReadOnlyList<AskJoobyAgentGuardRejection> agentGuardRejections)
        {
            var result = RunHealthEvaluator.Evaluate(runs, toolCalls, modelCalls, routings, agentGuardRejections);

            var payload = new
            {
                overallFlagCount = result.TotalFlags,
                toolCallRetryLoops = result.RetryLoops,
                handoffBounces = result.HandoffBounces,
                delegationFanOuts = result.FanOuts,
                routing = new
                {
                    total = result.RoutingTotal,
                    fallbackCount = result.RoutingFallbackCount,
                    fallbackRate = result.RoutingTotal > 0
                        ? (double)result.RoutingFallbackCount / result.RoutingTotal
                        : 0
                },
                agentGuardClusters = result.GuardClusters,
                effortWithoutOutput = result.EffortWithoutOutput,
                anomalousFinishReasons = result.AnomalousFinishReasons,
                maxRunDepth = result.MaxRunDepth
            };

            return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload, prettyJsonOptions));
        }

        private static void AppendSignalGroup(StringBuilder sb, string title, string description,
            List<string> items)
        {
            sb.AppendLine(
                $"- **{title}**: {(items.Count == 0 ? "none" : $"{items.Count} flagged")} -- {description}.");

            foreach (var item in items)
            {
                sb.AppendLine($"  - {item}");
            }
        }
    }
}