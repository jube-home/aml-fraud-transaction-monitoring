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

using Jube.AskJooby.Drift.Models;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Observability.Models;
using Jube.AskJooby.Routing;

namespace Jube.AskJooby.Health
{
    public static class TurnHealthEvaluator
    {
        private const int MinimumCallsForTokenRatio = 3;

        public static TurnHealthReport Evaluate(TurnHealthInput input, TurnHealthThresholds? thresholds = null)
        {
            var t = thresholds ?? TurnHealthThresholds.Default;
            var reasons = new List<TurnHealthReason>();
            var meters = Meters(input);
            var level = TurnHealthLevel.OnTrack;

            foreach (var meter in meters.Where(m => m.Limit > 0 && m.Key != TurnHealthMeterKey.Depth))
            {
                if (meter.Percent >= t.OffTrackPercent)
                {
                    reasons.Add(new TurnHealthReason(TurnHealthReasonCode.BudgetNearLimit, TurnHealthLevel.OffTrack,
                        meter.Used, meter.Limit, $"{Describe(meter.Key)} is at {meter.Percent}% of its limit.",
                        meter.Key.ToString()));
                }
                else if (meter.Percent >= t.WatchPercent)
                {
                    reasons.Add(new TurnHealthReason(TurnHealthReasonCode.BudgetNearLimit, TurnHealthLevel.Watching,
                        meter.Used, meter.Limit, $"{Describe(meter.Key)} is at {meter.Percent}% of its limit.",
                        meter.Key.ToString()));
                }
            }

            var signals = input.Exempt ? [] : input.DriftSignals.Distinct().ToList();

            reasons.AddRange(signals.Select(signal => DriftReason(signal, signals.Count)));

            var flags = (TurnHealthRunFlag)input.RunFlags;

            AddFlag(reasons, flags, TurnHealthRunFlag.RetryLoop, TurnHealthReasonCode.RetryLoop, input.RepeatedCalls,
                "The same tool was called again and again with identical arguments.");

            AddFlag(reasons, flags, TurnHealthRunFlag.FanOut, TurnHealthReasonCode.FanOut, input.Delegations,
                "One agent sent out many specialists.");

            AddFlag(reasons, flags, TurnHealthRunFlag.Bounce, TurnHealthReasonCode.Bounce, 1,
                "Work was handed on and came back to the same kind of agent.");

            AddFlag(reasons, flags, TurnHealthRunFlag.GuardBlock, TurnHealthReasonCode.GuardBlock, 1,
                "The guard blocked the same kind of thing several times.");

            AddFlag(reasons, flags, TurnHealthRunFlag.AnomalousFinish, TurnHealthReasonCode.AnomalousFinish, 1,
                "A model call ended on a token limit or a safety filter.");

            AddFlag(reasons, flags, TurnHealthRunFlag.OffAsk, TurnHealthReasonCode.OffAsk, 1,
                "The checked answer addressed only part of the request.");

            AddFlag(reasons, flags, TurnHealthRunFlag.NotWhatIAsked, TurnHealthReasonCode.NotWhatIAsked, 1,
                "Someone said the answer was not what they asked.");

            if (signals.Count == 0 && !input.Exempt && flags.HasFlag(TurnHealthRunFlag.Drift))
            {
                reasons.Add(new TurnHealthReason(TurnHealthReasonCode.DriftRecorded, TurnHealthLevel.Watching, 1, 0,
                    "The turn was recorded as moving away from the request."));
            }

            if (input.RouteStage != 0 && RoutingSafeguard.IsUncertain((AgentRoutingStage)input.RouteStage))
            {
                reasons.Add(new TurnHealthReason(TurnHealthReasonCode.RouteUncertain, TurnHealthLevel.OnTrack, 1, 0,
                    "The turn was routed by asking a model or by default, not by a rule or by meaning, so the route is the first thing to check if the answer missed."));
            }

            if (input.RouteDeclined)
            {
                reasons.Add(new TurnHealthReason(TurnHealthReasonCode.RouteDeclined, TurnHealthLevel.Watching, 1, 0,
                    "The specialist that answered said the request was outside its scope, so the next message is routed afresh."));
            }

            if (input.EndedOffTrack)
            {
                reasons.Add(new TurnHealthReason(TurnHealthReasonCode.EndedOffTrack, TurnHealthLevel.OffTrack, 1, 0,
                    "The turn was ended because it moved away from the request."));
            }

            var measures = new List<TurnEffortMeasure>();
            var effort = Effort(input, t, reasons, measures);

            level = reasons.Count == 0 ? level : reasons.Max(r => r.Severity);

            if (effort == TurnEffortGrade.Extreme && signals.Count > 0)
            {
                level = TurnHealthLevel.OffTrack;
            }

            if (level == TurnHealthLevel.OnTrack && effort != TurnEffortGrade.Proportionate)
            {
                level = TurnHealthLevel.Watching;
            }

            var ordered = reasons.OrderByDescending(r => r.Severity).ThenBy(r => (int)r.Code).ToList();
            var advice = Advise(level, effort, signals, meters, t, input);

            return new TurnHealthReport(level, effort, advice, ordered, meters, Summary(level, effort, advice),
                measures);
        }

        public static TurnHealthLevel Peak(TurnHealthLevel left, TurnHealthLevel right)
        {
            return (TurnHealthLevel)Math.Max((int)left, (int)right);
        }

        public static TurnEffortGrade Peak(TurnEffortGrade left, TurnEffortGrade right)
        {
            return (TurnEffortGrade)Math.Max((int)left, (int)right);
        }

        private static List<TurnHealthMeter> Meters(TurnHealthInput input)
        {
            var l = input.Limits;

            return
            [
                Meter(TurnHealthMeterKey.ModelCalls, input.ModelCalls, l.MaxModelCalls),
                Meter(TurnHealthMeterKey.ToolCalls, input.ToolCalls, l.MaxToolCalls),
                Meter(TurnHealthMeterKey.RagSearches, input.RagSearches, l.MaxRagSearches),
                Meter(TurnHealthMeterKey.Delegations, input.Delegations, l.MaxDelegations),
                Meter(TurnHealthMeterKey.Depth, input.Depth, l.MaxDepth),
                Meter(TurnHealthMeterKey.Tokens, input.Tokens, l.TokenBudget),
                Meter(TurnHealthMeterKey.Elapsed, (long)input.ElapsedSeconds, l.WallClockSeconds)
            ];
        }

        private static TurnHealthMeter Meter(TurnHealthMeterKey key, long used, long limit)
        {
            var percent = limit <= 0 ? 0 : (int)Math.Min(999, used * 100 / limit);

            return new TurnHealthMeter(key, used, limit, percent);
        }

        private static TurnHealthReason DriftReason(DriftSignal signal, int count)
        {
            var severity = count >= 2 ? TurnHealthLevel.OffTrack : TurnHealthLevel.Watching;

            return signal switch
            {
                DriftSignal.OffPlanSpawns => new TurnHealthReason(TurnHealthReasonCode.OffPlanSpawns, severity, 1, 0,
                    "A specialist was sent out that the plan did not ask for."),
                DriftSignal.PlanStalled => new TurnHealthReason(TurnHealthReasonCode.PlanStalled, severity, 1, 0,
                    "The plan has stopped moving."),
                DriftSignal.NoNewEvidence => new TurnHealthReason(TurnHealthReasonCode.NoNewEvidence, severity, 1, 0,
                    "Several tool calls in a row brought nothing new."),
                _ => new TurnHealthReason(TurnHealthReasonCode.NoPlan, severity, 1, 0,
                    "The work has grown without a plan being written.")
            };
        }

        private static void AddFlag(List<TurnHealthReason> reasons, TurnHealthRunFlag flags, TurnHealthRunFlag flag,
            TurnHealthReasonCode code, long value, string text)
        {
            if (flags.HasFlag(flag))
            {
                reasons.Add(new TurnHealthReason(code, TurnHealthLevel.Watching, value, 0, text));
            }
        }

        private static TurnEffortGrade Effort(TurnHealthInput input, TurnHealthThresholds t,
            List<TurnHealthReason> reasons, List<TurnEffortMeasure> measures)
        {
            var wasted = Math.Max(input.RepeatedCalls, input.NoNewResults);

            var overPlan = input.HasPlan ? Math.Max(0, input.Delegations - input.PlanSpecialistSteps) : 0;

            var perEvidence = input.ModelCalls >= MinimumCallsForTokenRatio
                ? input.Tokens / Math.Max(1, input.EvidenceItems)
                : 0;

            var graded = new[]
            {
                Grade(TurnHealthReasonCode.EffortRagSearches, input.RagSearches, t.HeavyRagSearches, t,
                    $"{input.RagSearches} documentation searches, where {t.HeavyRagSearches} is already heavy."),
                Grade(TurnHealthReasonCode.EffortToolCalls, input.ToolCalls, t.HeavyToolCalls, t,
                    $"{input.ToolCalls} tool calls, where {t.HeavyToolCalls} is already heavy."),
                Grade(TurnHealthReasonCode.EffortDelegations, input.Delegations, t.HeavyDelegations, t,
                    $"{input.Delegations} specialists sent out, where {t.HeavyDelegations} is already heavy."),
                Grade(TurnHealthReasonCode.EffortWastedCalls, wasted, t.HeavyWastedCalls, t,
                    $"{wasted} calls repeated an earlier one or added nothing."),
                Grade(TurnHealthReasonCode.EffortCallsAfterEvidence, input.CallsAfterEvidence,
                    t.HeavyCallsAfterEvidence, t,
                    $"{input.CallsAfterEvidence} calls were made after there was enough evidence to answer."),
                Grade(TurnHealthReasonCode.EffortTokensPerEvidence, perEvidence, t.HeavyTokensPerEvidence, t,
                    $"{perEvidence:N0} tokens were spent for each piece of evidence found."),
                Grade(TurnHealthReasonCode.EffortSpawnsOverPlan, overPlan, t.HeavySpawnsOverPlan, t,
                    $"{overPlan} more specialists were sent out than the plan has steps for.")
            };

            measures.AddRange(graded.Select(g => g.Measure));

            var offending = graded.Where(g => g.Grade != TurnEffortGrade.Proportionate).ToList();

            reasons.AddRange(offending.Select(item => item.Reason!));

            var worst = offending.Count == 0 ? TurnEffortGrade.Proportionate : offending.Max(o => o.Grade);

            return worst == TurnEffortGrade.Heavy && offending.Count(o => o.Grade == TurnEffortGrade.Heavy) >= 3
                ? TurnEffortGrade.Extreme
                : worst;
        }

        private static (TurnEffortGrade Grade, TurnHealthReason? Reason, TurnEffortMeasure Measure) Grade(
            TurnHealthReasonCode code, long value, long heavy, TurnHealthThresholds t, string text)
        {
            if (heavy <= 0 || value < heavy)
            {
                return (TurnEffortGrade.Proportionate, null,
                    new TurnEffortMeasure(code, value, Math.Max(0, heavy), TurnEffortGrade.Proportionate));
            }

            var extreme = value >= Math.Ceiling(heavy * Math.Max(1.0, t.ExtremeMultiplier));
            var grade = extreme ? TurnEffortGrade.Extreme : TurnEffortGrade.Heavy;

            return (grade, new TurnHealthReason(code, TurnHealthLevel.Watching, value, heavy, text),
                new TurnEffortMeasure(code, value, heavy, grade));
        }

        private static TurnHealthAdvice Advise(TurnHealthLevel level, TurnEffortGrade effort,
            IReadOnlyCollection<DriftSignal> signals, IReadOnlyList<TurnHealthMeter> meters,
            TurnHealthThresholds t, TurnHealthInput input)
        {
            if (level == TurnHealthLevel.OnTrack)
            {
                return TurnHealthAdvice.Continue;
            }

            if (input.EndedOffTrack || meters.Any(m => m.Limit > 0 && m.Key != TurnHealthMeterKey.Depth
                                                    && m.Percent >= t.OffTrackPercent)
                                    || level == TurnHealthLevel.OffTrack)
            {
                return TurnHealthAdvice.AnswerNow;
            }

            if (signals.Contains(DriftSignal.OffPlanSpawns) || input.Delegations >= t.HeavyDelegations)
            {
                return TurnHealthAdvice.StopDelegating;
            }

            return effort == TurnEffortGrade.Proportionate && signals.Count == 0
                ? TurnHealthAdvice.Continue
                : TurnHealthAdvice.Narrow;
        }

        private static string Summary(TurnHealthLevel level, TurnEffortGrade effort, TurnHealthAdvice advice)
        {
            var head = level switch
            {
                TurnHealthLevel.OnTrack => "On track",
                TurnHealthLevel.Watching => "Watching",
                _ => "Off track"
            };

            var load = effort == TurnEffortGrade.Proportionate ? string.Empty : $", effort {effort}";

            var next = advice switch
            {
                TurnHealthAdvice.AnswerNow => " Answer now with what has been found.",
                TurnHealthAdvice.Narrow => " Narrow the question and stop widening the search.",
                TurnHealthAdvice.StopDelegating => " Stop sending out specialists and use what they returned.",
                _ => string.Empty
            };

            return $"{head}{load}.{next}";
        }

        private static string Describe(TurnHealthMeterKey key)
        {
            return key switch
            {
                TurnHealthMeterKey.ModelCalls => "Model calls",
                TurnHealthMeterKey.ToolCalls => "Tool calls",
                TurnHealthMeterKey.RagSearches => "Documentation searches",
                TurnHealthMeterKey.Delegations => "Specialists sent out",
                TurnHealthMeterKey.Depth => "Delegation depth",
                TurnHealthMeterKey.Tokens => "Tokens",
                _ => "Time"
            };
        }
    }
}
