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
    using Models;
    using StackExchange.Redis;

    public sealed class RespOrchestratorWriterLoop(
        IConnectionMultiplexer multiplexer,
        string instanceName,
        int intervalMilliseconds)
    {
        private const int GapThresholdMilliseconds = 200;
        private const int MaximumInFlight = 2000;
        private const int VerifyBatch = 500;
        private static readonly TimeSpan expiry = TimeSpan.FromMinutes(15);

        private readonly ConcurrentQueue<RespOrchestratorAcknowledgedWrite> acknowledged = new();
        private readonly Lock gate = new();
        private readonly string run = Guid.NewGuid().ToString("N")[..8];
        private bool failing;
        private int inFlight;
        private long lastSucceededSent;
        private long lastSucceeded;

        public async Task RunAsync(CancellationToken token)
        {
            var database = multiplexer.GetDatabase();
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(intervalMilliseconds));
            long sequence = 0;

            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                if (Volatile.Read(ref inFlight) < MaximumInFlight)
                {
                    _ = WriteAsync(database, $"jube:chaos:{{w}}:{instanceName}:{run}:{++sequence}");
                }
            }
        }

        public async Task VerifyAsync(CancellationToken token)
        {
            var database = multiplexer.GetDatabase();
            var written = acknowledged.ToArray();
            var lost = new List<long>();
            var unread = 0;

            foreach (var batch in written.Chunk(VerifyBatch))
            {
                var found = await Task.WhenAll(batch.Select(write => ExistsAsync(database, write.Key, token)))
                    .ConfigureAwait(false);

                for (var index = 0; index < batch.Length; index++)
                {
                    switch (found[index])
                    {
                        case null:
                            unread++;

                            break;
                        case false:
                            lost.Add(batch[index].AcknowledgedMilliseconds);

                            break;
                    }
                }
            }

            var range = lost.Count == 0 ? "" : $" firstLost={lost.Min()} lastLost={lost.Max()}";

            RespOrchestratorOutput.Write("VERIFY",
                $"acked={written.Length} lost={lost.Count} unread={unread} lastOk={Volatile.Read(ref lastSucceeded)}{range}");
        }

        private static async Task<bool?> ExistsAsync(IDatabase database, string key, CancellationToken token)
        {
            for (var attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    return await database.KeyExistsAsync(key, CommandFlags.DemandMaster).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    await Task.Delay(200, token).ConfigureAwait(false);
                }
            }

            return null;
        }

        private async Task WriteAsync(IDatabase database, string key)
        {
            Interlocked.Increment(ref inFlight);
            var sent = RespOrchestratorOutput.Now;

            try
            {
                await database.StringSetAsync(key, sent, expiry).ConfigureAwait(false);
                var completed = RespOrchestratorOutput.Now;
                acknowledged.Enqueue(new RespOrchestratorAcknowledgedWrite(key, completed));

                lock (gate)
                {
                    lastSucceeded = completed;

                    if (sent <= lastSucceededSent)
                    {
                        return;
                    }

                    if (lastSucceededSent > 0 && sent - lastSucceededSent > GapThresholdMilliseconds)
                    {
                        RespOrchestratorOutput.Write("GAP",
                            $"from={lastSucceededSent} to={completed} sent={sent} ms={completed - lastSucceededSent}");
                    }

                    lastSucceededSent = sent;
                    failing = false;
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                var elapsed = RespOrchestratorOutput.Now - sent;

                lock (gate)
                {
                    if (!failing)
                    {
                        failing = true;
                        RespOrchestratorOutput.Write("WRITEFAIL",
                            $"sent={sent} after={elapsed} {ex.GetType().Name}: {ex.Message[..Math.Min(160, ex.Message.Length)]}");
                    }
                }
            }
            finally
            {
                Interlocked.Decrement(ref inFlight);
            }
        }
    }
}