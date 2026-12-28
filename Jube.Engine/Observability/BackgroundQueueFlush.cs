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
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Observability.NpgsqlEventCounterBridge;
using Jube.Data.Poco;
using Jube.Data.Query.GetProcessOutboxDepthQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.Models;
using log4net;
using RabbitMQ.Client;

namespace Jube.Engine.Observability
{
    public static class BackgroundQueueFlush
    {
        public const string OutboxPending = "ProcessOutbox:Pending";
        public const string OutboxProcessing = "ProcessOutbox:Processing";
        public const string OutboxDead = "ProcessOutbox:Dead";
        public const string PoolBusy = "ConnectionPool:Busy";
        public const string PoolIdle = "ConnectionPool:Idle";
        public const string PoolMaximum = "ConnectionPool:Max";
        public const string ConsumersSuffix = ":Consumers";
        public const int DefaultDepthWarnThreshold = 10000;

        public static readonly string[] AmqpQueueNames =
            ["jubeNotifications", "jubeWebhooks", "jubeProcesses", "jubeInbound"];

        private static readonly TimeSpan deepWarnInterval = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan deadWarnInterval = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan droppedWarnInterval = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan samplerWarnInterval = TimeSpan.FromMinutes(15);

        public static int ParseDepthWarnThreshold(string setting)
        {
            return int.TryParse(setting, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) &&
                   value >= 0
                ? value
                : DefaultDepthWarnThreshold;
        }

        public static async Task<int> FlushAsync(DbContext dbContext, string instance, DateTime createdDate, ILog log,
            IConnection amqpConnection, IBackgroundQueueRegistry queues, int depthWarnThreshold,
            CancellationToken token)
        {
            List<(string Name, BackgroundQueueSample Sample)> samples =
            [
                .. queues.SampleAll(log),
                .. await SampleOutboxAsync(dbContext, createdDate, log, token).ConfigureAwait(false)
            ];

            if (amqpConnection != null)
            {
                var amqp = SampleAmqp(amqpConnection, log);

                samples.AddRange(amqp);
                WarnNoConsumers(log, instance, amqp);
            }

            samples.AddRange(SamplePool());

            if (samples.Count == 0)
            {
                return 0;
            }

            foreach (var (name, sample) in samples)
            {
                Warn(log, instance, name, sample, depthWarnThreshold);

                var tags = new TagList
                {
                    { "sampler", "Queue:" + name },
                    { "outcome", sample.Dropped > 0 ? "error" : sample.Depth == 0 ? "skipped" : "ok" }
                };
                EngineDiagnostics.SamplerCount.Add(1, tags);
            }

            var models = samples.Select(s => new BackgroundQueuePerformanceCounter
            {
                Instance = instance,
                CreatedDate = createdDate,
                Queue = s.Name,
                Depth = s.Sample.Depth,
                MaximumDepth = s.Sample.EffectiveMaximumDepth,
                Enqueued = s.Sample.Enqueued,
                Dequeued = s.Sample.Dequeued,
                Dropped = s.Sample.Dropped,
                OldestMilliseconds = s.Sample.OldestMilliseconds
            }).ToList();

            var repository = new BackgroundQueuePerformanceCounterRepository(dbContext);
            await repository.BulkCopyAsync(models, token).ConfigureAwait(false);

            return models.Count;
        }

        public static async Task<IReadOnlyList<(string Name, BackgroundQueueSample Sample)>> SampleOutboxAsync(
            DbContext dbContext, DateTime now, ILog log, CancellationToken token)
        {
            try
            {
                short[] statuses =
                [
                    (short)ProcessOutboxStatus.Pending, (short)ProcessOutboxStatus.Processing,
                    (short)ProcessOutboxStatus.Dead
                ];

                var rows = await new GetProcessOutboxDepthQuery(dbContext).ExecuteAsync(statuses, token)
                    .ConfigureAwait(false);

                return
                [
                    (OutboxPending, OutboxSample(rows.FirstOrDefault(r => r.StatusId == statuses[0]), now)),
                    (OutboxProcessing, OutboxSample(rows.FirstOrDefault(r => r.StatusId == statuses[1]), now)),
                    (OutboxDead, OutboxSample(rows.FirstOrDefault(r => r.StatusId == statuses[2]), now))
                ];
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                ThrottledLogger.Warn(log, "BackgroundQueue.SamplerFailed:ProcessOutbox", samplerWarnInterval,
                    $"Background queue sampler for the process outbox failed with {ex.GetType().Name}: {ex.Message.ReplaceLineEndings(" ")}. " +
                    "The outbox rows are skipped for this minute.");

                return [];
            }
        }

        public static IReadOnlyList<(string Name, BackgroundQueueSample Sample)> SampleAmqp(IConnection connection,
            ILog log)
        {
            var results = new List<(string, BackgroundQueueSample)>();

            foreach (var queue in AmqpQueueNames)
            {
                // codeql[cs/missed-using-statement]
                IModel channel = null;

                try
                {
                    if (!connection.IsOpen)
                    {
                        throw new InvalidOperationException("The AMQP connection is closed.");
                    }

                    channel = connection.CreateModel();
                    var declared = channel.QueueDeclarePassive(queue);

                    results.Add(("AMQP:" + queue, new BackgroundQueueSample(declared.MessageCount)));
                    results.Add(("AMQP:" + queue + ConsumersSuffix, new BackgroundQueueSample(declared.ConsumerCount)));
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    try
                    {
                        ThrottledLogger.Warn(log, "BackgroundQueue.SamplerFailed:AMQP:" + queue, samplerWarnInterval,
                            $"Background queue sampler for AMQP queue {queue} failed with {ex.GetType().Name}: {ex.Message.ReplaceLineEndings(" ")}. " +
                            "The queue is skipped for this minute.");
                    }
                    catch (Exception logFailure) when (logFailure is not OutOfMemoryException)
                    {
                        Trace.TraceError(
                            $"Background queue sampler for AMQP queue {queue} failure could not be logged: {logFailure.GetType().Name}.");
                    }
                }
                finally
                {
                    try
                    {
                        channel?.Dispose();
                    }
                    catch (Exception disposeFailure) when (disposeFailure is not OutOfMemoryException)
                    {
                        Trace.TraceWarning(
                            $"Background queue sampler could not dispose the channel for AMQP queue {queue}: {disposeFailure.GetType().Name}.");
                    }
                }
            }

            return results;
        }

        public static IReadOnlyList<(string Name, BackgroundQueueSample Sample)> SamplePool()
        {
            var usage = NpgsqlEventCounterBridge.PoolUsage();

            if (usage == null)
            {
                return [];
            }

            return
            [
                (PoolBusy, new BackgroundQueueSample(usage.Busy)),
                (PoolIdle, new BackgroundQueueSample(usage.Idle)),
                (PoolMaximum, new BackgroundQueueSample(usage.Maximum))
            ];
        }

        public static void Warn(ILog log, string instance, string name, BackgroundQueueSample sample,
            int depthWarnThreshold)
        {
            if (!log.IsWarnEnabled)
            {
                return;
            }

            var gauge = IsGauge(name);

            if (name == OutboxDead && sample.Depth > 0)
            {
                ThrottledLogger.Warn(log, "BackgroundQueue.Dead:" + name, deadWarnInterval,
                    $"{sample.Depth} process outbox row(s) are Dead on instance {instance}: the oldest has been dead for " +
                    $"{TimeSpan.FromMilliseconds(sample.OldestMilliseconds ?? 0).TotalMinutes:0} minute(s). A dead row is a lost process launch " +
                    "and is never retried or purged; see the process status page for its reason code.");
            }

            if (!gauge && name != OutboxDead && depthWarnThreshold > 0 && sample.Depth >= depthWarnThreshold)
            {
                ThrottledLogger.Warn(log, "BackgroundQueue.Deep:" + name, deepWarnInterval,
                    $"Background queue {name} on instance {instance} holds {sample.Depth} item(s), at or over its warn " +
                    $"threshold of {depthWarnThreshold} (BackgroundQueueDepthWarnThreshold), so work is waiting longer than usual.");
            }

            if (!gauge && sample.Dropped > 0)
            {
                ThrottledLogger.Warn(log, "BackgroundQueue.Dropped:" + name, droppedWarnInterval,
                    $"Background queue {name} on instance {instance} dropped {sample.Dropped} item(s) in the last minute " +
                    "because it was full, so that work was lost.");
            }
        }

        public static bool IsGauge(string name)
        {
            return name.StartsWith("ConnectionPool:", StringComparison.Ordinal) ||
                   name.EndsWith(ConsumersSuffix, StringComparison.Ordinal);
        }

        public static void WarnNoConsumers(ILog log, string instance,
            IEnumerable<(string Name, BackgroundQueueSample Sample)> samples)
        {
            var byName = samples.ToDictionary(s => s.Name, s => s.Sample);

            foreach (var queue in AmqpQueueNames)
            {
                if (byName.TryGetValue("AMQP:" + queue, out var backlog) &&
                    byName.TryGetValue("AMQP:" + queue + ConsumersSuffix, out var consumers) &&
                    backlog.Depth > 0 && consumers.Depth == 0)
                {
                    ThrottledLogger.Warn(log, "BackgroundQueue.NoConsumer:" + queue, deepWarnInterval,
                        $"AMQP queue {queue} holds {backlog.Depth} message(s) and has no consumer on instance {instance}, " +
                        "so nothing is draining it.");
                }
            }
        }

        private static BackgroundQueueSample OutboxSample(GetProcessOutboxDepthQueryDto row, DateTime now)
        {
            if (row == null)
            {
                return new BackgroundQueueSample(0);
            }

            return new BackgroundQueueSample(row.Count,
                OldestMilliseconds: Math.Max(0, (long)(now - row.Oldest).TotalMilliseconds));
        }
    }
}