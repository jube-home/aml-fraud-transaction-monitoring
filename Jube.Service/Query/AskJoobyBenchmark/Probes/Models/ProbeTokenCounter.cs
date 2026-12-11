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

namespace Jube.Service.Query.AskJoobyBenchmark.Probes.Models
{
    public sealed class ProbeTokenCounter
    {
        private long input;
        private long output;

        public long Input => Interlocked.Read(ref input);

        public long Output => Interlocked.Read(ref output);

        public void Add(long inputTokens, long outputTokens)
        {
            Interlocked.Add(ref input, inputTokens);
            Interlocked.Add(ref output, outputTokens);
        }
    }
}
