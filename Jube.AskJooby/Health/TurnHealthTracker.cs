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

using Jube.AskJooby.Health.Models;

namespace Jube.AskJooby.Health
{
    public sealed class TurnHealthTracker
    {
        public const string RagSearchToolName = "SearchRag";

        private readonly Lock gate = new();
        private int ragSearches;
        private int depth;
        private int outcomesAtSufficiency = -1;
        private int lastSignature;
        private bool loud;
        private int peakLevel = (int)TurnHealthLevel.OnTrack;
        private int peakEffort = (int)TurnEffortGrade.Proportionate;

        public int RagSearches
        {
            get
            {
                lock (gate)
                {
                    return ragSearches;
                }
            }
        }

        public int Depth
        {
            get
            {
                lock (gate)
                {
                    return depth;
                }
            }
        }

        public TurnHealthLevel PeakLevel
        {
            get
            {
                lock (gate)
                {
                    return (TurnHealthLevel)peakLevel;
                }
            }
        }

        public TurnEffortGrade PeakEffort
        {
            get
            {
                lock (gate)
                {
                    return (TurnEffortGrade)peakEffort;
                }
            }
        }

        public void NoteTool(string toolName)
        {
            if (!string.Equals(toolName, RagSearchToolName, StringComparison.Ordinal))
            {
                return;
            }

            lock (gate)
            {
                ragSearches++;
            }
        }

        public void NoteDepth(int reached)
        {
            lock (gate)
            {
                depth = Math.Max(depth, reached);
            }
        }

        public void NoteEvidence(int novel, int outcomes, int sufficientItems)
        {
            lock (gate)
            {
                if (outcomesAtSufficiency < 0 && novel >= sufficientItems)
                {
                    outcomesAtSufficiency = outcomes;
                }
            }
        }

        public int CallsAfterEvidence(int outcomes)
        {
            lock (gate)
            {
                return outcomesAtSufficiency < 0 ? 0 : Math.Max(0, outcomes - outcomesAtSufficiency);
            }
        }

        public void Observe(TurnHealthReport report)
        {
            lock (gate)
            {
                peakLevel = Math.Max(peakLevel, (int)report.Level);
                peakEffort = Math.Max(peakEffort, (int)report.Effort);
            }
        }

        public bool Changed(TurnHealthReport report)
        {
            lock (gate)
            {
                var quiet = report is { Level: TurnHealthLevel.OnTrack, Effort: TurnEffortGrade.Proportionate };

                if (quiet && !loud)
                {
                    return false;
                }

                loud |= !quiet;

                var signature = HashCode.Combine((int)report.Level, (int)report.Effort, (int)report.Advice,
                    report.Reasons.Aggregate(0, (current, reason) => HashCode.Combine(current, (int)reason.Code,
                        (int)reason.Severity)),
                    report.Meters.Aggregate(0, (current, meter) => HashCode.Combine(current, meter.Percent / 10)));

                if (signature == lastSignature)
                {
                    return false;
                }

                lastSignature = signature;

                return true;
            }
        }
    }
}
