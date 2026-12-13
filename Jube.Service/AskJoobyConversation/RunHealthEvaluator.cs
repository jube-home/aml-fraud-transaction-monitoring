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

using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation.Models;

namespace Jube.Service.AskJoobyConversation
{
    public static class RunHealthEvaluator
    {
        public const int RetryLoopThreshold = 3;
        public const int FanOutThreshold = 5;
        public const int GuardRejectionClusterThreshold = 3;
        public const int EffortfulModelCallThreshold = 3;

        public static RunHealthReport Evaluate(
            IReadOnlyList<AskJoobyRun> runs,
            IReadOnlyList<AskJoobyToolCall> toolCalls,
            IReadOnlyList<AskJoobyModelCall> modelCalls,
            IReadOnlyList<AskJoobyRouting> routings,
            IReadOnlyList<AskJoobyAgentGuardRejection> agentGuardRejections)
        {
            var findings = new List<RunHealthFinding>();
            var runsById = runs.Where(r => r.Id != 0).ToDictionary(r => r.Id);

            var retryLoops = new List<string>();

            foreach (var group in toolCalls
                         .Where(c => c.AskJoobyRunId is not null && !string.IsNullOrEmpty(c.Arguments))
                         .GroupBy(c => (c.AskJoobyRunId, c.ToolName, c.Arguments))
                         .Where(g => g.Count() >= RetryLoopThreshold))
            {
                retryLoops.Add($"Run #{group.Key.AskJoobyRunId} called **{group.Key.ToolName}** {group.Count()} " +
                               "times with identical arguments.");
                findings.Add(new RunHealthFinding(AskJoobyRunHealthFlag.RetryLoop, group.Key.AskJoobyRunId,
                    group.Key.ToolName ?? string.Empty, group.Count()));
            }

            var handoffBounces = new List<string>();

            foreach (var run in runs)
            {
                if (run.ParentAskJoobyRunId is not { } parentId || !runsById.TryGetValue(parentId, out var parent))
                {
                    continue;
                }

                if (parent.ParentAskJoobyRunId is not { } grandparentId ||
                    !runsById.TryGetValue(grandparentId, out var grandparent))
                {
                    continue;
                }

                if (!string.Equals(run.AgentType, grandparent.AgentType, StringComparison.Ordinal))
                {
                    continue;
                }

                handoffBounces.Add($"Run #{run.Id} ({run.AgentType}) bounced back to the same agent type as " +
                                   $"grandparent run #{grandparentId}, via run #{parentId} " +
                                   $"({parent.AgentType}).");
                findings.Add(new RunHealthFinding(AskJoobyRunHealthFlag.Bounce, run.Id, run.AgentType ?? string.Empty,
                    1));
            }

            var fanOuts = new List<string>();

            foreach (var group in runs
                         .GroupBy(r => r.ParentAskJoobyRunId ?? 0)
                         .Where(g => g.Key != 0 && g.Count() > FanOutThreshold))
            {
                fanOuts.Add($"Run #{group.Key} spawned {group.Count()} child runs.");
                findings.Add(new RunHealthFinding(AskJoobyRunHealthFlag.FanOut, group.Key, string.Empty,
                    group.Count()));
            }

            var routingFallbackCount = routings.Count(r => r.Stage is 3 or 5);

            if (routingFallbackCount > 0)
            {
                findings.Add(new RunHealthFinding(AskJoobyRunHealthFlag.RoutingFallback, null, string.Empty,
                    routingFallbackCount));
            }

            var guardClusters = new List<string>();

            foreach (var group in agentGuardRejections
                         .Where(r => !string.IsNullOrEmpty(r.RuleName))
                         .GroupBy(r => r.RuleName)
                         .Where(g => g.Count() >= GuardRejectionClusterThreshold))
            {
                guardClusters.Add($"**{group.Key}** fired {group.Count()} time(s).");
                findings.Add(new RunHealthFinding(AskJoobyRunHealthFlag.GuardBlock, null, group.Key, group.Count()));
            }

            var modelCallCountByRunId = modelCalls
                .Where(m => m.AskJoobyRunId is not null)
                .GroupBy(m => m.AskJoobyRunId!.Value)
                .ToDictionary(g => g.Key, g => g.Count());

            var effortWithoutOutput = new List<string>();

            foreach (var run in runs.Where(r => modelCallCountByRunId.TryGetValue(r.Id, out var count)
                                                && count >= EffortfulModelCallThreshold
                                                && string.IsNullOrEmpty(r.Result)))
            {
                effortWithoutOutput.Add($"Run #{run.Id} ({run.AgentType}) made {modelCallCountByRunId[run.Id]} " +
                                        "model call(s) but produced no Result.");
                findings.Add(new RunHealthFinding(AskJoobyRunHealthFlag.EffortNoOutput, run.Id,
                    run.AgentType ?? string.Empty, modelCallCountByRunId[run.Id]));
            }

            var anomalousFinishReasons = new List<string>();

            foreach (var call in modelCalls.Where(m => m.FinishReasonId is (byte)AskJoobyFinishReason.Length or
                         (byte)AskJoobyFinishReason.ContentFilter))
            {
                var agentType = call.AskJoobyRunId is { } runId && runsById.TryGetValue(runId, out var run)
                    ? run.AgentType
                    : "-";

                var reason = (AskJoobyFinishReason)call.FinishReasonId!.Value == AskJoobyFinishReason.Length
                    ? "Length (token limit)"
                    : "ContentFilter (safety filter)";

                anomalousFinishReasons.Add(
                    $"Run #{call.AskJoobyRunId?.ToString() ?? "-"} ({agentType})'s model call ended with " +
                    $"{reason}.");
                findings.Add(new RunHealthFinding(AskJoobyRunHealthFlag.AnomalousFinish, call.AskJoobyRunId,
                    ((AskJoobyFinishReason)call.FinishReasonId!.Value).ToString(), 1));
            }

            return new RunHealthReport(retryLoops, handoffBounces, fanOuts,
                runs.Count == 0 ? 0 : runs.Max(r => r.Depth ?? 0), routings.Count, routingFallbackCount,
                guardClusters, effortWithoutOutput, anomalousFinishReasons, findings);
        }
    }
}