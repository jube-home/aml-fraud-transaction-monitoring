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

using StackExchange.Redis;

namespace Jube.Test.Cache.Models
{
    internal sealed class FakeInnerRetryPolicy(bool shouldRetry) : IReconnectRetryPolicy
    {
        public int CallCount { get; private set; }
        public long LastCurrentRetryCount { get; private set; }
        public int LastTimeElapsedMilliseconds { get; private set; }

        public bool ShouldRetry(long currentRetryCount, int timeElapsedMillisecondsSinceLastRetry)
        {
            CallCount++;
            LastCurrentRetryCount = currentRetryCount;
            LastTimeElapsedMilliseconds = timeElapsedMillisecondsSinceLastRetry;

            return shouldRetry;
        }
    }
}
