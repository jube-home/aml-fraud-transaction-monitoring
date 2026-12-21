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

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules
{
    public static class CheckSuppressedResponseElevationExtensions
    {
        public static bool CheckSuppressedResponseElevation(this Context context)
        {
            if (!context.Effects.Allows(ReplayEffect.ResponseElevationLimit))
            {
                context.TraceLog($"is reprocessing, so the live response elevation limit is not consulted.");

                return false;
            }

            if (!context.EntityAnalysisModel.Flags.EnableResponseElevationLimit)
            {
                context.TraceLog(
                    $"does not have response elevation limit enabled, so the limit is not consulted.");

                return false;
            }

            var balance = context.EntityAnalysisModel.ConcurrentQueues.ResponseElevationEntries.Count;
            var threshold = context.EntityAnalysisModel.Counters.MaxResponseElevationThreshold;

            if (balance >= threshold)
            {
                context.TraceLog(
                    $"has a response elevation balance of {balance} which has reached the threshold of {threshold}.");

                return true;
            }

            context.TraceLog(
                $"has a response elevation balance of {balance} which is under the threshold of {threshold}.");

            return false;
        }
    }
}