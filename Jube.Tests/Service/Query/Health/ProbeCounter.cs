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

using System.Threading;

namespace Jube.Test.Service.Query.Health
{
    public sealed class ProbeCounter
    {
        private int peak;
        private int running;

        public int Peak => Volatile.Read(ref peak);

        public void Enter()
        {
            var now = Interlocked.Increment(ref running);
            int seen;

            do
            {
                seen = Volatile.Read(ref peak);
            } while (now > seen && Interlocked.CompareExchange(ref peak, now, seen) != seen);
        }

        public void Exit()
        {
            Interlocked.Decrement(ref running);
        }
    }
}
