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

using System;
using System.Collections.Concurrent;

namespace Jube.Engine.EntityAnalysisModelInvoke.Replay
{
    public sealed class ReplayAbstractionCoverage
    {
        private readonly ConcurrentDictionary<int, bool> covered = new();
        private readonly ConcurrentDictionary<string, bool> holds = new(StringComparer.Ordinal);

        public DateTime? Horizon { get; set; }

        public static bool WindowIsCovered(bool holdsTransaction, DateTime? horizon, int fetched, int limit,
            DateTime? oldestFetched, DateTime windowStart)
        {
            if (!holdsTransaction)
            {
                return false;
            }

            if (horizon.HasValue && windowStart < horizon.Value)
            {
                return false;
            }

            return !(fetched >= limit && (!oldestFetched.HasValue || oldestFetched.Value > windowStart));
        }

        public void RecordHolds(string groupingKey, bool holdsTransaction)
        {
            holds[groupingKey] = holdsTransaction;
        }

        public void Assess(int abstractionRuleId, string groupingKey, int fetched, int limit,
            DateTime? oldestFetched, DateTime windowStart)
        {
            covered[abstractionRuleId] = WindowIsCovered(holds.TryGetValue(groupingKey, out var held) && held,
                Horizon, fetched, limit, oldestFetched, windowStart);
        }

        public bool Covers(int abstractionRuleId)
        {
            return covered.TryGetValue(abstractionRuleId, out var value) && value;
        }
    }
}
