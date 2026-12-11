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

namespace Jube.CLI.RespOrchestrator
{
    using System.Collections.Concurrent;
    using StackExchange.Redis;

    public sealed class RespOrchestratorPublishLoop(IConnectionMultiplexer multiplexer, string instanceName)
    {
        private const string Channel = "jube:chaos:publish";
        private const int IntervalMilliseconds = 100;
        private const int StallMilliseconds = 500;

        private readonly ConcurrentDictionary<string, int> deliveries = new();
        private long failed;
        private long maximumPublishMilliseconds;
        private long published;

        public async Task RunAsync(CancellationToken token)
        {
            var subscriber = multiplexer.GetSubscriber();
            var channel = RedisChannel.Literal(Channel);

            await SubscribeAsync(subscriber, channel, token).ConfigureAwait(false);

            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(IntervalMilliseconds));
            long sequence = 0;

            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                var started = RespOrchestratorOutput.Now;

                try
                {
                    await subscriber.PublishAsync(channel, $"{instanceName}:{++sequence}").ConfigureAwait(false);
                    published++;
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    failed++;
                }

                var elapsed = RespOrchestratorOutput.Now - started;
                maximumPublishMilliseconds = Math.Max(maximumPublishMilliseconds, elapsed);

                if (elapsed > StallMilliseconds)
                {
                    RespOrchestratorOutput.Write("PUBSTALL", $"from={started} ms={elapsed}");
                }
            }
        }

        private async Task SubscribeAsync(ISubscriber subscriber, RedisChannel channel, CancellationToken token)
        {
            Action<RedisChannel, RedisValue> handler = (_, message) =>
                deliveries.AddOrUpdate(message.ToString(), 1, (_, count) => count + 1);

            while (true)
            {
                try
                {
                    await subscriber.SubscribeAsync(channel, handler).ConfigureAwait(false);

                    return;
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    RespOrchestratorOutput.Write("SUBSCRIBEFAIL", ex.GetType().Name);
                    await subscriber.UnsubscribeAsync(channel, handler, CommandFlags.FireAndForget)
                        .ConfigureAwait(false);
                    await Task.Delay(IntervalMilliseconds, token).ConfigureAwait(false);
                }
            }
        }

        public void Report()
        {
            var own = deliveries.Keys.Count(key => key.StartsWith(instanceName + ":", StringComparison.Ordinal));
            var duplicated = deliveries.Values.Count(count => count > 1);
            var maximum = deliveries.Values.DefaultIfEmpty(0).Max();

            RespOrchestratorOutput.Write("PUBSUB",
                $"published={published} failed={failed} ownReceived={own} received={deliveries.Count} " +
                $"duplicated={duplicated} maxDeliveries={maximum} maxPublishMs={maximumPublishMilliseconds}");

            deliveries.Clear();
            published = 0;
            failed = 0;
            maximumPublishMilliseconds = 0;
        }
    }
}
