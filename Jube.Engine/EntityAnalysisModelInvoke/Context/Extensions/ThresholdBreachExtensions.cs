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
using Jube.Dto.Options;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions
{
    public static class ThresholdBreachExtensions
    {
        public static Context ComputeThresholdBreaches(this Context context)
        {
            var thresholds = context.Snapshot.MonitoringThresholds;

            if (thresholds.Count == 0)
            {
                return context;
            }

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            Dictionary<string, bool> breaches = null;
            List<string> breached = null;

            for (var i = 0; i < thresholds.Count; i++)
            {
                var threshold = thresholds[i];
                double score;

                switch (threshold.SourceId)
                {
                    case (short)ModelDriftSource.Exhaustive:
                        if (payload.ExhaustiveAdaptation == null ||
                            !payload.ExhaustiveAdaptation.TryGetValue(threshold.Name, out score))
                        {
                            continue;
                        }

                        break;
                    case (short)ModelDriftSource.AdvancedAnalytics:
                        if (payload.AdvancedAnalyticsAdaptation == null ||
                            !payload.AdvancedAnalyticsAdaptation.TryGetValue(threshold.Name, out score))
                        {
                            continue;
                        }

                        break;
                    case (short)ModelDriftSource.HttpAdaptation:
                        if (payload.HttpAdaptation == null ||
                            !payload.HttpAdaptation.TryGetValue(threshold.Name, out var adaptation) ||
                            adaptation?.Value == null || adaptation.IsSuppressed)
                        {
                            continue;
                        }

                        score = adaptation.Value.Value;

                        break;
                    default:
                        continue;
                }

                var breach = score >= threshold.Threshold;

                breaches ??= new Dictionary<string, bool>(thresholds.Count);

                if (breaches.TryGetValue(threshold.Name, out var existing))
                {
                    if (existing || !breach)
                    {
                        continue;
                    }
                }

                breaches[threshold.Name] = breach;

                if (breach)
                {
                    (breached ??= new List<string>(thresholds.Count)).Add(threshold.Name);
                }
            }

            payload.ThresholdBreach = breaches;
            payload.ThresholdBreached = breached ?? [];

            return context;
        }
    }
}
