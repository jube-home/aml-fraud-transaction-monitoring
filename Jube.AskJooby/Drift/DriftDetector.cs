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

namespace Jube.AskJooby.Drift
{
    public sealed class DriftDetector(DriftOptions options)
    {
        private readonly Lock gate = new();
        private string? lastFingerprint;
        private int lastAligned;
        private int lastNovel;
        private int seenReplans;
        private int offPlanBaseline;
        private int toolsAtReset;
        private int planProgressCall;
        private int steersSent;
        private int steersAllowed = 1;
        private int? steerCall;
        private int emitted;
        private bool stopped;

        public DriftOptions Options => options;

        public int SteersSent
        {
            get
            {
                lock (gate)
                {
                    return steersSent;
                }
            }
        }

        public DriftVerdict Evaluate(DriftObservation observation)
        {
            lock (gate)
            {
                var calls = observation.ModelCalls;

                var planMoved = observation.HasPlan && observation.PlanFingerprint != lastFingerprint;
                var aligned = observation.AlignedSpawns > lastAligned;
                var novel = observation.NovelEvidence > lastNovel;
                var replanned = observation.Replans > seenReplans;

                if (observation.HasPlan)
                {
                    lastFingerprint = observation.PlanFingerprint;
                }

                lastAligned = observation.AlignedSpawns;
                lastNovel = observation.NovelEvidence;
                seenReplans = observation.Replans;

                if (planMoved || aligned)
                {
                    planProgressCall = calls;
                }

                if (replanned && observation.PlanReasoned)
                {
                    steersAllowed++;
                    Reset(observation);

                    return new DriftVerdict(DriftAction.None, [], false, true);
                }

                if (steerCall is not null && (planMoved || aligned || novel))
                {
                    Reset(observation);

                    return new DriftVerdict(DriftAction.None, [], false, true);
                }

                if (options.Mode == DriftMode.Off || stopped || observation.Exempt || calls <= options.GraceModelCalls)
                {
                    return DriftVerdict.None;
                }

                var signals = Signals(observation, calls);

                if (signals.Count == 0)
                {
                    emitted = 0;

                    return DriftVerdict.None;
                }

                var advancing = observation.HasPlan && calls - planProgressCall < options.StallModelCalls;

                if (signals.Count == 1 && advancing)
                {
                    return DriftVerdict.None;
                }

                var mask = Mask(signals);
                var raised = mask != emitted;
                emitted = mask;

                switch (options.Mode)
                {
                    case >= DriftMode.Steer when steerCall is null && steersSent < steersAllowed:
                        steersSent++;
                        steerCall = calls;

                        return new DriftVerdict(DriftAction.Steer, signals, true, false);
                    case DriftMode.Enforce when steerCall is { } steered
                                                && calls - steered >= options.SteerWindowCalls:
                        stopped = true;

                        return new DriftVerdict(DriftAction.Stop, signals, true, false);
                }

                return new DriftVerdict(raised ? DriftAction.Observed : DriftAction.None, signals, raised, false);
            }
        }

        private List<DriftSignal> Signals(DriftObservation observation, int calls)
        {
            var signals = new List<DriftSignal>();

            if (observation.OffPlanSpawns - offPlanBaseline >= options.OffPlanSpawns)
            {
                signals.Add(DriftSignal.OffPlanSpawns);
            }

            if (observation.HasPlan && calls - planProgressCall >= options.StallModelCalls)
            {
                signals.Add(DriftSignal.PlanStalled);
            }

            if (Math.Min(observation.NoEvidenceStreak, observation.ToolOutcomes - toolsAtReset)
                >= options.NoEvidenceCalls)
            {
                signals.Add(DriftSignal.NoNewEvidence);
            }

            if (observation is { PlanDue: true, HasPlan: false })
            {
                signals.Add(DriftSignal.NoPlan);
            }

            return signals;
        }

        private void Reset(DriftObservation observation)
        {
            offPlanBaseline = observation.OffPlanSpawns;
            toolsAtReset = observation.ToolOutcomes;
            planProgressCall = observation.ModelCalls;
            steerCall = null;
            emitted = 0;
        }

        private static int Mask(IReadOnlyList<DriftSignal> signals)
        {
            return signals.Aggregate(0, (current, signal) => current | 1 << ((int)signal - 1));
        }
    }
}