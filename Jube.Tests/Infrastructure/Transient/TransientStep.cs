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
using System.Threading.Tasks;
using Npgsql;

namespace Jube.Test.Infrastructure.Transient
{
    public static class TransientStep
    {
        public const int Attempts = 3;

        private static readonly TimeSpan pause = TimeSpan.FromMilliseconds(250);
        private static readonly TimeSpan limit = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan interval = TimeSpan.FromMilliseconds(20);

        public static Task OpenAsync(NpgsqlConnection connection)
        {
            return RetryAsync(() => connection.OpenAsync(CancellationToken.None), TransientFault.PostgresConnect);
        }

        public static Task RetryAsync(Func<Task> step, Func<Exception, bool> transient)
        {
            return RetryAsync(async () =>
            {
                await step();

                return true;
            }, transient);
        }

        public static async Task<T> RetryAsync<T>(Func<Task<T>> step, Func<Exception, bool> transient)
        {
            for (var attempt = 1;; attempt++)
            {
                try
                {
                    return await step();
                }
                catch (Exception exception) when (attempt < Attempts && transient(exception))
                {
                    await Task.Delay(pause * attempt, CancellationToken.None);
                }
            }
        }

        public static Task UntilAsync(Func<bool> observed, string because, TimeSpan? within = null,
            TimeSpan? every = null)
        {
            return UntilAsync(() => Task.FromResult(observed()), because, within, every);
        }

        public static async Task UntilAsync(Func<Task<bool>> observed, string because, TimeSpan? within = null,
            TimeSpan? every = null)
        {
            if (!await HoldsAsync(observed, within ?? limit, every))
            {
                throw new TimeoutException("Gave up waiting for: " + because);
            }
        }

        public static Task<bool> HoldsAsync(Func<bool> observed, TimeSpan within, TimeSpan? every = null)
        {
            return HoldsAsync(() => Task.FromResult(observed()), within, every);
        }

        public static async Task<bool> HoldsAsync(Func<Task<bool>> observed, TimeSpan within, TimeSpan? every = null)
        {
            var deadline = DateTime.UtcNow + within;

            while (DateTime.UtcNow < deadline)
            {
                if (await observed())
                {
                    return true;
                }

                await Task.Delay(every ?? interval, CancellationToken.None);
            }

            return await observed();
        }
    }
}
