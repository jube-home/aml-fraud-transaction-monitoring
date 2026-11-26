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

namespace Jube.Engine.BackgroundTasks.TaskStarters
{
    using System;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using log4net;

    public sealed class AmqpConcurrencyLimiter(int limit) : IDisposable
    {
        public const int DefaultLimit = 50;

        private readonly SemaphoreSlim gate = new(limit, limit);

        public int Limit { get; } = limit;

        public void Dispose()
        {
            gate.Dispose();
        }

        public static AmqpConcurrencyLimiter FromSetting(string value, ILog log)
        {
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) &&
                parsed > 0)
            {
                return new AmqpConcurrencyLimiter(parsed);
            }

            if (log is { IsWarnEnabled: true })
            {
                log.Warn(
                    $"AmqpPrefetch is '{value}', which is not a positive whole number. The AMQP consumers that auto acknowledge will process at most {DefaultLimit} messages at once.");
            }

            return new AmqpConcurrencyLimiter(DefaultLimit);
        }

        public async Task RunAsync(Func<Task> work, CancellationToken token)
        {
            try
            {
                await gate.WaitAsync(token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            try
            {
                await work().ConfigureAwait(false);
            }
            finally
            {
                gate.Release();
            }
        }
    }
}
