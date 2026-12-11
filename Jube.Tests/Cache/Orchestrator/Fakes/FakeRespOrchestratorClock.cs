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
using System.Threading;
using Jube.Cache.Orchestrator.Interfaces;

namespace Jube.Test.Cache.Orchestrator.Fakes
{
    public sealed class FakeRespOrchestratorClock : IRespOrchestratorClock
    {
        private static readonly DateTime origin = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private long monotonic = 1000;

        public DateTime UtcNow => origin.AddMilliseconds(MonotonicMilliseconds);

        public long MonotonicMilliseconds => Interlocked.Read(ref monotonic);

        public void Advance(long milliseconds)
        {
            Interlocked.Add(ref monotonic, milliseconds);
        }
    }
}
