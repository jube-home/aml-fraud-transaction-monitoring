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

using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Health;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Observability.Models;
using Jube.Data.Poco;
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery;
using Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery;
using Jube.Data.Repository.Models;
using Jube.Dto.Query.AskJoobyRunMonitor;
using Jube.Service.AskJoobyConversation;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.Query.AskJoobyRunMonitor.Models;
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery.Models;

namespace Jube.Service.Query.AskJoobyRunMonitor
{
    public static class AskJoobyRunMonitorTurnBuilder
    {
        private static readonly AskJoobyRunHealthFlag[] badgeOrder =
        [
            AskJoobyRunHealthFlag.RetryLoop, AskJoobyRunHealthFlag.FanOut, AskJoobyRunHealthFlag.Bounce,
            AskJoobyRunHealthFlag.OffPlan, AskJoobyRunHealthFlag.Drift, AskJoobyRunHealthFlag.WrapUp,
            AskJoobyRunHealthFlag.GuardBlock, AskJoobyRunHealthFlag.EffortNoOutput, AskJoobyRunHealthFlag.Steered,
            AskJoobyRunHealthFlag.UserStopped, AskJoobyRunHealthFlag.AnomalousFinish,
            AskJoobyRunHealthFlag.RoutingFallback, AskJoobyRunHealthFlag.OffAsk,
            AskJoobyRunHealthFlag.NotWhatIAsked
        ];

        public static AskJoobyRunMonitorTurn Assemble(GetAskJoobyRunMonitorTurnFactsQueryRunDto root,
            GetAskJoobyRunMonitorTurnFactsQueryDto facts,
            DateTime liveSince, TurnHealthThresholds? thresholds = null, TurnHealthLimits? limits = null)
        {
            var runs = facts.Runs.Where(w => w.RootRunId == root.Id).ToList();
            var runIds = runs.Select(s => s.Id).ToHashSet();
            var toolCalls = facts.ToolCalls.Where(w => runIds.Contains(w.RunId)).ToList();
            var modelCalls = facts.ModelCalls.Where(w => runIds.Contains(w.RunId)).ToList();
            var state = AskJoobyRunMonitorStates.Of(root.StatusId, root.StopReasonId,
                root.LastActivityDate ?? root.CreatedDate, liveSince);

            var events = facts.Events.Where(w => w.RootRunId == root.Id).ToList();

            var path = AskJoobyRunPathBuilder.Build(root, runs, toolCalls, Outcome(root, state), events);

            var routings = facts.Routings.Where(w => w.Id == root.RoutingId)
                .Select(s => new AskJoobyRouting { Id = s.Id, Stage = s.Stage, AgentType = s.AgentType }).ToList();

            var end = (root.CreatedDate ?? DateTime.UtcNow).AddMilliseconds(root.DurationMs ?? 0).AddSeconds(2);

            var turnGuard = facts.GuardRejections
                .Where(w => w.ConversationId == root.ConversationId && w.CreatedDate >= root.CreatedDate
                                                                    && (root.DurationMs == null ||
                                                                        w.CreatedDate <= end))
                .ToList();

            var guard = turnGuard
                .Select(s => new AskJoobyAgentGuardRejection { RuleName = s.RuleName, PipelineName = s.PipelineName })
                .ToList();

            var health = RunHealthEvaluator.Evaluate(
                [
                    .. runs.Select(s => new AskJoobyRun
                    {
                        Id = s.Id, ParentAskJoobyRunId = s.ParentRunId, AgentType = s.AgentType, Depth = s.Depth,
                        Result = s.Result
                    })
                ],
                [
                    .. toolCalls.Select(s => new AskJoobyToolCall
                    {
                        Id = s.Id, AskJoobyRunId = s.RunId, ToolName = s.ToolName, Arguments = s.Arguments
                    })
                ],
                [
                    .. modelCalls.Select(s => new AskJoobyModelCall
                    {
                        Id = s.Id, AskJoobyRunId = s.RunId, FinishReasonId = s.FinishReasonId
                    })
                ],
                routings, guard);

            var flags = health.Flags;

            if (path.OffPlan > 0)
            {
                flags |= AskJoobyRunHealthFlag.OffPlan;
            }

            if (state == AskJoobyRunMonitorState.WrappedUp)
            {
                flags |= AskJoobyRunHealthFlag.WrapUp;
            }

            if (events.Any(a => a.KindId is (short)AskJoobyTurnEventKind.DriftDetected
                    or (short)AskJoobyTurnEventKind.DriftSteer)
                || root.StopReasonId == AskJoobyRunMonitorStates.DriftStop)
            {
                flags |= AskJoobyRunHealthFlag.Drift;
            }

            if (events.Any(a => a.KindId == (short)AskJoobyTurnEventKind.UserSteer))
            {
                flags |= AskJoobyRunHealthFlag.Steered;
            }

            if (root.StopReasonId == AskJoobyRunMonitorStates.UserStoppedStop
                || events.Any(a => a.KindId == (short)AskJoobyTurnEventKind.UserStop))
            {
                flags |= AskJoobyRunHealthFlag.UserStopped;
            }

            if (events.Any(a => a.KindId == (short)AskJoobyTurnEventKind.UserFlag))
            {
                flags |= AskJoobyRunHealthFlag.NotWhatIAsked;
            }

            if (events.Any(a => a.KindId == (short)AskJoobyTurnEventKind.OnTaskVerdict
                                && OnTaskVerdictDetail.IsOffAsk(a.DetailJson)))
            {
                flags |= AskJoobyRunHealthFlag.OffAsk;
            }

            var turnHealth = AskJoobyRunMonitorTurnHealth.Evaluate(root, runs, toolCalls, modelCalls, events, path,
                flags, DateTime.UtcNow, thresholds, limits,
                facts.Routings.FirstOrDefault(f => f.Id == root.RoutingId)?.Stage ?? 0);

            return new AskJoobyRunMonitorTurn(root, runs, toolCalls, modelCalls, turnGuard, path, health, flags,
                events, turnHealth);
        }

        public static AskJoobyRunMonitorRowDto Row(AskJoobyRunMonitorTurn turn,
            GetAskJoobyRunMonitorTurnFactsQueryDto facts,
            DateTime liveSince, int askCharacters)
        {
            var root = turn.Root;
            var state = AskJoobyRunMonitorStates.Of(root.StatusId, root.StopReasonId,
                root.LastActivityDate ?? root.CreatedDate, liveSince);
            var runIds = turn.Runs.Select(s => s.Id).ToHashSet();

            var costs = facts.Costs.Where(w => runIds.Contains(w.RunId)).ToList();
            var routing = facts.Routings.FirstOrDefault(f => f.Id == root.RoutingId);

            var activity = turn.ToolCalls.Select(s => s.CreatedDate)
                .Concat(turn.ModelCalls.Select(s => s.CreatedDate)).Concat(turn.Runs.Select(s => s.CreatedDate))
                .Concat([root.LastActivityDate])
                .Where(w => w != null).DefaultIfEmpty(null).Max();

            var ownTools = turn.ToolCalls.Where(w => !AskJoobyRunPathBuilder.IsSpawnTool(w.ToolName)).ToList();
            var slowest = ownTools.Where(w => w.DurationMs is > 0).OrderByDescending(o => o.DurationMs)
                .ThenBy(o => o.Id).FirstOrDefault();

            var verdict = turn.Events.LastOrDefault(l => l.KindId == (short)AskJoobyTurnEventKind.OnTaskVerdict);

            return new AskJoobyRunMonitorRowDto
            {
                RootRunId = root.Id,
                ConversationId = root.ConversationId,
                ModelMs = turn.ModelCalls.Sum(s => s.DurationMs ?? 0),
                ToolMs = ownTools.Sum(s => s.DurationMs ?? 0),
                FirstChunkMs = turn.ModelCalls.Where(w => w.RunId == root.Id).OrderBy(o => o.Id)
                    .Select(s => s.FirstChunkMs).FirstOrDefault(),
                SlowestTool = slowest?.ToolName,
                SlowestToolMs = slowest?.DurationMs,
                FailedToolCalls = turn.ToolCalls.Count(c => c.StatusId == (byte)AskJoobyToolCallStatus.Failed),
                RepeatedToolCalls = turn.ToolCalls.GroupBy(g => (g.RunId, g.ToolName, g.Arguments))
                    .Sum(s => s.Count() - 1),
                GuardRejections = turn.GuardRejections.Count,
                Verdict = OnTaskVerdictDetail.Addresses(verdict?.DetailJson),
                Flagged = turn.Events.Any(a => a.KindId == (short)AskJoobyTurnEventKind.UserFlag),
                ResumeFromRunId = root.ResumeFromRunId,
                Compacted = turn.Events.Any(a => a.KindId == (short)AskJoobyTurnEventKind.Compacted),
                CreatedUser = root.CreatedUser,
                CreatedDate = root.CreatedDate,
                LastActivityDate = activity,
                Ask = Excerpt(root.Task, askCharacters),
                Agent = root.AgentType,
                RoutingStage = routing?.Stage is { } stage ? ((AgentRoutingStage)stage).ToString() : null,
                StateId = (int)state,
                StopReasonId = root.StopReasonId,
                StopReason = root.StopReasonId is { } stop && Enum.IsDefined(typeof(TurnStopReason), (int)stop)
                    ? ((TurnStopReason)stop).ToString()
                    : null,
                DurationMs = root.DurationMs,
                InputTokens = turn.ModelCalls.Sum(s => (long)(s.InputTokens ?? 0)),
                OutputTokens = turn.ModelCalls.Sum(s => (long)(s.OutputTokens ?? 0)),
                CachedInputTokens = turn.ModelCalls.Sum(s => (long)(s.CachedInputTokens ?? 0)),
                Cost = costs.Count == 0 ? null : costs.Sum(s => s.TotalCost ?? 0),
                Agents = Math.Max(0, turn.Runs.Count - 1),
                ToolCalls = turn.ToolCalls.Count,
                ModelCalls = turn.ModelCalls.Count,
                PlanSteps = turn.Path.PlanSteps,
                PlanStepsDelegated = turn.Path.PlanStepsDelegated,
                OffPlan = turn.Path.OffPlan,
                Health = Badges(turn.Flags),
                SettingsStamp = root.SettingsStamp,
                PromptAdditionsHash = root.PromptAdditionsHash,
                StopRequestedDate = root.StopRequestedDate,
                HealthLevel = turn.TurnHealth.Level.ToString(),
                HealthEffort = turn.TurnHealth.Effort.ToString(),
                PeakHealthLevel = Peak(turn.TurnHealth.Level, root.PeakHealthLevelId).ToString(),
                PeakHealthEffort = Peak(turn.TurnHealth.Effort, root.PeakHealthEffortId).ToString(),
                ProcessInstanceId = root.ProcessInstanceId
            };
        }

        public static TurnHealthLevel Peak(TurnHealthLevel computed, byte? stored)
        {
            return stored is { } id && Enum.IsDefined((TurnHealthLevel)id)
                ? TurnHealthEvaluator.Peak(computed, (TurnHealthLevel)id)
                : computed;
        }

        public static TurnEffortGrade Peak(TurnEffortGrade computed, byte? stored)
        {
            return stored is { } id && Enum.IsDefined((TurnEffortGrade)id)
                ? TurnHealthEvaluator.Peak(computed, (TurnEffortGrade)id)
                : computed;
        }

        public static List<string> Badges(AskJoobyRunHealthFlag flags)
        {
            return [.. badgeOrder.Where(w => flags.HasFlag(w)).Select(s => s.ToString())];
        }

        public static string Excerpt(string? text, int characters)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return text.Length <= characters ? text : text[..characters];
        }

        private static string Outcome(GetAskJoobyRunMonitorTurnFactsQueryRunDto root, AskJoobyRunMonitorState state)
        {
            return root.StopReasonId is { } stop && Enum.IsDefined(typeof(TurnStopReason), (int)stop)
                ? ((TurnStopReason)stop).ToString()
                : state.ToString();
        }
    }
}