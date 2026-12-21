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

namespace Jube.Rag.Embedding
{
    internal sealed class RagEmbeddingDelayTimeProvider(
        TimeProvider inner,
        Func<TimeSpan, CancellationToken, Task> delay) : TimeProvider
    {
        public override long TimestampFrequency => inner.TimestampFrequency;

        public override long GetTimestamp()
        {
            return inner.GetTimestamp();
        }

        public override DateTimeOffset GetUtcNow()
        {
            return inner.GetUtcNow();
        }

        public override TimeZoneInfo LocalTimeZone => inner.LocalTimeZone;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            return new DelayTimer(callback, state, dueTime, delay);
        }

        private sealed class DelayTimer : ITimer
        {
            private int disposed;

            public DelayTimer(TimerCallback callback, object? state, TimeSpan dueTime,
                Func<TimeSpan, CancellationToken, Task> delay)
            {
                if (dueTime < TimeSpan.Zero)
                {
                    return;
                }

                _ = Task.Run(async () =>
                {
                    await delay(dueTime, CancellationToken.None).ConfigureAwait(false);

                    if (Volatile.Read(ref disposed) == 0)
                    {
                        callback(state);
                    }
                });
            }

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                return true;
            }

            public void Dispose()
            {
                Volatile.Write(ref disposed, 1);
            }

            public ValueTask DisposeAsync()
            {
                Dispose();

                return ValueTask.CompletedTask;
            }
        }
    }
}