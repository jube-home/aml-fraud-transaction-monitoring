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

using Jube.Service.Exceptions.SoakProbe;

namespace Jube.Service.SoakProbe
{
    public sealed class SoakProbeRetention(long maximumTotalBytes = SoakProbeRetention.MaximumTotalBytes)
    {
        public const long MinimumBytesPerCall = 1;

        public const long MaximumBytesPerCall = 67108864;

        public const long MaximumTotalBytes = 1073741824;

        // ReSharper disable once CollectionNeverQueried.Local
        private readonly List<byte[]> held = [];

        private readonly Lock gate = new();

        private long total;

        public long Total
        {
            get
            {
                lock (gate)
                {
                    return total;
                }
            }
        }

        public long Retain(long bytes)
        {
            if (bytes is < MinimumBytesPerCall or > MaximumBytesPerCall)
            {
                throw new RetainBytesOutOfRangeException(MinimumBytesPerCall, MaximumBytesPerCall);
            }

            lock (gate)
            {
                if (total + bytes > maximumTotalBytes)
                {
                    throw new RetainTotalExceededException(maximumTotalBytes);
                }

                held.Add(new byte[bytes]);
                total += bytes;

                return total;
            }
        }
    }
}