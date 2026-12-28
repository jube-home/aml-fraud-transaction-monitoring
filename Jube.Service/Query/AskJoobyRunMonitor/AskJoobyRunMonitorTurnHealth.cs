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

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Jube.AskJooby.Drift;
using Jube.AskJooby.Drift.Models;
using Jube.AskJooby.Health;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Routing;
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery;
using Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.Query.AskJoobyRunMonitor.Models;
using Jube.Data.Query.Models;

namespace Jube.Service.Query.AskJoobyRunMonitor
{
    public static class AskJoobyRunMonitorTurnHealth
    {
        private const string PlanToolName = "WritePlan";
        private const string NothingNew = "Nothing new";

        public static TurnHealthReport Evaluate(
            GetAskJoobyRunMonitorTurnFactsQueryRunDto root,
            IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryRunDto> runs,
            IReadOnlyList<AskJoobyRunMonitorTurnToolCallDto> toolCalls,
            IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryModelCallDto> modelCalls,
            IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryEventDto> events,
            AskJoobyRunPathResult path,
            AskJoobyRunHealthFlag flags,
            DateTime now,
            TurnHealthThresholds? thresholds = null,
            TurnHealthLimits? limits = null,
            int routeStage = 0)
        {
            var ordered = toolCalls.Where(w => w.ToolName != PlanToolName)
                .OrderBy(o => o.CreatedDate ?? DateTime.MinValue).ThenBy(o => o.Id).ToList();

            var t = thresholds ?? TurnHealthThresholds.Default;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var novel = 0;
            var noNew = 0;
            var atSufficiency = -1;

            for (var i = 0; i < ordered.Count; i++)
            {
                var call = ordered[i];
                var fresh = !string.IsNullOrWhiteSpace(call.Result) && seen.Add(Fingerprint(call.Result));

                var isNovel = fresh
                              && call.StatusId is null or (byte)AskJoobyToolCallStatus.Completed
                              && !call.Result!.TrimStart().StartsWith(NothingNew, StringComparison.OrdinalIgnoreCase);

                if (isNovel)
                {
                    novel++;
                }
                else
                {
                    noNew++;
                }

                if (atSufficiency < 0 && novel >= t.EvidenceSufficientItems)
                {
                    atSufficiency = i + 1;
                }
            }

            var repeated = ordered
                .Where(w => !string.IsNullOrEmpty(w.Arguments))
                .GroupBy(g => (g.RunId, g.ToolName, g.Arguments))
                .Sum(g => g.Count() - 1);

            var end = root.DurationMs is { } duration
                ? duration / 1000.0
                : Math.Max(0, (now - (root.CreatedDate ?? now)).TotalSeconds);

            var exempt = runs.Any(a => DriftExemptions.IsTrainingAgent(a.AgentType))
                         || ordered.Any(a => DriftExemptions.IsWorkflowTool(a.ToolName ?? string.Empty));

            var hasPlan = events.Any(a => a.KindId == (short)AskJoobyTurnEventKind.PlanWritten)
                          || toolCalls.Any(a => a.ToolName == PlanToolName);

            var input = new TurnHealthInput(
                modelCalls.Count,
                ordered.Count,
                ordered.Count(c => c.ToolName == TurnHealthTracker.RagSearchToolName),
                Math.Max(0, runs.Count - 1),
                runs.Count == 0 ? 0 : runs.Max(m => m.Depth ?? 0),
                modelCalls.Sum(s => (long)(s.InputTokens ?? 0) + (s.OutputTokens ?? 0)),
                end,
                limits ?? TurnHealthLimits.Default,
                Signals(events),
                (int)flags & (int)(TurnHealthRunFlag.RetryLoop | TurnHealthRunFlag.FanOut | TurnHealthRunFlag.Bounce
                                   | TurnHealthRunFlag.Drift | TurnHealthRunFlag.GuardBlock
                                   | TurnHealthRunFlag.AnomalousFinish | TurnHealthRunFlag.OffAsk
                                   | TurnHealthRunFlag.NotWhatIAsked),
                repeated,
                noNew,
                hasPlan,
                path.PlanStepsDelegated,
                novel,
                atSufficiency < 0 ? 0 : ordered.Count - atSufficiency,
                root.StopReasonId == AskJoobyRunMonitorStates.DriftStop,
                exempt,
                routeStage,
                RoutingSafeguard.IsDecline(root.Result));

            return TurnHealthEvaluator.Evaluate(input, t);
        }

        private static List<DriftSignal> Signals(IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryEventDto> events)
        {
            var signals = new HashSet<DriftSignal>();

            foreach (var evt in events.Where(w => w.KindId == (short)AskJoobyTurnEventKind.DriftDetected))
            {
                try
                {
                    using var document = JsonDocument.Parse(evt.DetailJson ?? "{}");

                    if (!document.RootElement.TryGetProperty("signals", out var array)
                        || array.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (var item in array.EnumerateArray())
                    {
                        if (Enum.TryParse<DriftSignal>(item.GetString(), out var signal))
                        {
                            signals.Add(signal);
                        }
                    }
                }
                // codeql[cs/empty-catch-block]
                catch (JsonException)
                {
                }
            }

            return [.. signals];
        }

        private static string Fingerprint(string text)
        {
            var normalised = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                .ToLowerInvariant();

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalised)));
        }
    }
}