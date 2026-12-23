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
using Jube.Engine.Helpers;
using System.Threading;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules
{
    public static class ActivationRuleFinishResponseElevationExtensions
    {
        public static void ActivationRuleFinishResponseElevation(this Context context, double responseElevation)
        {
            if (!context.Effects.Allows(ReplayEffect.ModelCounters) || responseElevation is not > 0)
            {
                return;
            }

            Interlocked.Increment(ref context.EntityAnalysisModel.Counters.ModelResponseElevationCounter);
            InterlockedSum.Add(ref context.EntityAnalysisModel.Counters.ModelResponseElevationSum, responseElevation);

            context.TraceLog(
                $"response elevation is greater than zero and has incremented Response Elevation Counter which has a value of {context.EntityAnalysisModel.Counters.ModelResponseElevationCounter}.");
        }
    }
}