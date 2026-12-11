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

using MessagePack;

namespace Jube.RespMessageQueue.Models
{
    public sealed class RespMessageQueueOptions
    {
        public const long DefaultMaximumLength = 100_000_000;

        public required MessagePackSerializerOptions SerializerOptions { get; init; }
        public long MaximumLength { get; init; } = DefaultMaximumLength;
        public TimeSpan HeartbeatInterval { get; init; } = TimeSpan.FromSeconds(20);
        public TimeSpan HeartbeatExpiry { get; init; } = TimeSpan.FromSeconds(60);
        public TimeSpan SweepInterval { get; init; } = TimeSpan.FromSeconds(60);
        public TimeSpan IdleDelay { get; init; } = TimeSpan.FromMilliseconds(100);
        public Func<bool>? SweepSuspended { get; init; }
    }
}
