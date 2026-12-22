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

namespace Jube.Engine.Helpers
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using BackgroundTasks.Context;
    using BackgroundTasks.TaskStarters.Models;
    using Dto.Hold;
    using RespMessageQueue.Models;

    public static class HoldLegRecorder
    {
        public static async Task RecordAsync(Context context, RespMessageQueueOwner owner,
            Guid entityAnalysisModelInstanceEntryGuid, ResponseHoldLeg leg, CancellationToken token = default)
        {
            var message = new HoldLegMessage
            {
                EntityAnalysisModelInstanceEntryGuid = entityAnalysisModelInstanceEntryGuid,
                Leg = leg,
                EnqueuedDate = DateTime.UtcNow
            };
            var backoff = RespMessageQueueRelay.DefaultInitialBackoff;

            while (true)
            {
                try
                {
                    await context.ConcurrentQueues.PendingHoldLegs.EnqueueAsync(owner, message, token)
                        .ConfigureAwait(false);

                    return;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    context.Services.Log.Error(
                        $"Hold Leg: the {leg.KindId} leg for {entityAnalysisModelInstanceEntryGuid} could not be queued ({ex.GetType().Name}); trying again.");

                    await Task.Delay(backoff, token).ConfigureAwait(false);

                    var doubled = backoff + backoff;
                    backoff = doubled < RespMessageQueueRelay.DefaultMaximumBackoff
                        ? doubled
                        : RespMessageQueueRelay.DefaultMaximumBackoff;
                }
            }
        }
    }
}