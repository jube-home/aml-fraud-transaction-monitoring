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

using System.Threading.Channels;
using Jube.LoadTest.Interfaces;
using Jube.LoadTest.Models;

namespace Jube.LoadTest
{
    public sealed class RequestDispatcher(
        ILoadClock clock,
        IRequestSender sender,
        ChannelWriter<ResponseSample> rows,
        double successSampleRate,
        string endpoint,
        string phase)
    {
        public async Task<ResponseSample> DispatchAsync(ScheduledSend scheduled, long txnId, long accountId,
            string payload)
        {
            var startTicks = clock.Ticks;
            var scheduleLagMs = TicksToMilliseconds(startTicks - scheduled.DueTicks);

            var result = await sender.SendAsync(payload).ConfigureAwait(false);

            var responseMs = TicksToMilliseconds(clock.Ticks - startTicks);

            var sample = new ResponseSample(DateTime.UtcNow, txnId, accountId, responseMs,
                result.ImplicitAsyncTimedOut, result.Outcome.Label, result.Outcome.StatusCode,
                Math.Max(0, scheduleLagMs), endpoint, phase);

            if (!result.Outcome.IsSuccess || ShouldSampleSuccess())
            {
                rows.TryWrite(sample);
            }

            return sample;
        }

        private bool ShouldSampleSuccess()
        {
            return successSampleRate >= 1 || (successSampleRate > 0 && Random.Shared.NextDouble() < successSampleRate);
        }

        private double TicksToMilliseconds(long ticks)
        {
            return ticks * 1000.0 / clock.Frequency;
        }
    }
}