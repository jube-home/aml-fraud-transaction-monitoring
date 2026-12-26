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

using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using System;
using System.Threading;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules
{
    public static class ActivationRuleResponseElevationAddToCountersExtensions
    {
        public static void ActivationRuleResponseElevationAddToCounters(this Context context)
        {
            var responseElevation = context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value;

            if (responseElevation is not > 0)
            {
                return;
            }

            if (context.Effects.Allows(ReplayEffect.BillingJournal))
            {
                Interlocked.Increment(ref context.EntityAnalysisModel.Counters.ResponseElevationCount);
                context.EntityAnalysisModel.ConcurrentQueues.BillingResponseElevationJournal.Enqueue(DateTime.UtcNow);

                context.TraceLog(
                    $"the response elevation is greater than 0 and has incremented counters for throttling. The Billing Response Elevation Count is {context.EntityAnalysisModel.Counters.ResponseElevationCount}.");
            }

            if (!context.EntityAnalysisModel.Flags.EnableResponseElevationLimit ||
                !context.Effects.Allows(ReplayEffect.ResponseElevationLimit))
            {
                return;
            }

            context.EntityAnalysisModel.ConcurrentQueues.ResponseElevationEntries.Enqueue(new ResponseElevation
            {
                CreatedDate = DateTime.UtcNow,
                Value = responseElevation
            });

            context.TraceLog(
                $"has noted the response elevation on the limit queue. There are {context.EntityAnalysisModel.ConcurrentQueues.ResponseElevationEntries.Count} in queue.");
        }
    }
}