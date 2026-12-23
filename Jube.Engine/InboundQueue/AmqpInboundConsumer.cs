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
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.Engine.InboundQueue.Models;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.PlatformHold;
using log4net;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Jube.Engine.InboundQueue
{
    public sealed class AmqpInboundConsumer(
        IModel channel,
        ILog log,
        string queue,
        bool durable,
        ushort prefetch,
        Func<bool> modelsLoaded,
        Func<Guid, InboundModelState> modelState,
        Func<Guid, byte[], CancellationToken, Task<bool>> invoke,
        CancellationToken token,
        int notReadyDelayMilliseconds = 1000,
        IBackgroundJobRegistry backgroundJobs = null)
    {
        public const string ModelHeader = "EntityAnalysisModelGuid";
        private readonly BackgroundJob job = (backgroundJobs ?? new BackgroundJobRegistry()).Register("AmqpTask");
        private readonly Lock channelLock = new();
        private EventingBasicConsumer consumer;
        private string consumerTag;
        private int inFlight;
        private PlatformHoldConsumption consumption;

        public void Start()
        {
            lock (channelLock)
            {
                channel.QueueDeclare(queue, durable, false, false, null);
                channel.BasicQos(0, prefetch, false);
            }

            consumption = new PlatformHoldConsumption(Consume, Cancel,
                ex => log.Error("AMQP Inbound: changing the consumer for the platform hold failed.", ex));

            consumption.Start();
        }

        public async Task StopAsync()
        {
            consumption?.Stop();

            while (Volatile.Read(ref inFlight) > 0)
            {
                if (PlatformHoldGate.IsHeld())
                {
                    PlatformHoldShutdown.SkipsStoreWork("AmqpInboundConsumer", log.Info);

                    break;
                }

                await Task.Delay(50, CancellationToken.None).ConfigureAwait(false);
            }
        }

        private void Consume()
        {
            lock (channelLock)
            {
                consumer = new EventingBasicConsumer(channel);
                consumer.Received += (sender, ea) =>
                {
                    Interlocked.Increment(ref inFlight);
                    _ = Task.Run(() => HandleAsync(ea));
                };

                consumerTag = channel.BasicConsume(queue, false, consumer);
            }
        }

        private void Cancel()
        {
            lock (channelLock)
            {
                if (consumerTag is not null && channel.IsOpen)
                {
                    channel.BasicCancel(consumerTag);
                }
            }
        }

        public static Guid? ParseModel(IBasicProperties properties)
        {
            if (properties?.Headers is null || !properties.Headers.TryGetValue(ModelHeader, out var header))
            {
                return null;
            }

            var text = header switch
            {
                byte[] bytes => Encoding.UTF8.GetString(bytes),
                string s => s,
                _ => null
            };

            return Guid.TryParse(text, out var guid) ? guid : null;
        }

        private async Task HandleAsync(BasicDeliverEventArgs ea)
        {
            using var run = job.Start();

            try
            {
                if (token.IsCancellationRequested)
                {
                    run.Skipped();
                    Settle(ea, InboundDisposition.Requeue, "Cancellation requested before processing.");

                    return;
                }

                var guid = ParseModel(ea.BasicProperties);

                if (guid is null)
                {
                    run.Skipped();
                    Settle(ea, InboundDisposition.Drop, "The EntityAnalysisModelGuid header is missing or not a Guid.");

                    return;
                }

                if (!modelsLoaded())
                {
                    run.Skipped();
                    await Task.Delay(notReadyDelayMilliseconds, CancellationToken.None).ConfigureAwait(false);
                    Settle(ea, InboundDisposition.Requeue, "The models have not loaded yet.");

                    return;
                }

                var state = modelState(guid.Value);

                if (state != InboundModelState.Ready)
                {
                    run.Skipped();
                    Settle(ea, ea.Redelivered ? InboundDisposition.Drop : InboundDisposition.Requeue,
                        $"Model {guid} is {state}.");

                    return;
                }

                bool ok;

                try
                {
                    ok = await invoke(guid.Value, ea.Body.ToArray(), token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    run.Skipped();
                    Settle(ea, InboundDisposition.Requeue, "Cancelled while processing.");

                    return;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    run.Failed(ex);
                    log.Error($"AMQP Inbound: processing for model {guid} failed.", ex);
                    Settle(ea, ea.Redelivered ? InboundDisposition.Drop : InboundDisposition.Requeue,
                        "Processing failed.");

                    return;
                }

                if (ok)
                {
                    run.Items(1);
                }
                else
                {
                    run.Skipped();
                }

                Settle(ea,
                    ok ? InboundDisposition.Ack : ea.Redelivered ? InboundDisposition.Drop : InboundDisposition.Requeue,
                    ok ? null : "The model produced no response.");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                run.Failed(ex);
                log.Error("AMQP Inbound: settling a message failed; the broker will redeliver it.", ex);
            }
            finally
            {
                Interlocked.Decrement(ref inFlight);
            }
        }

        private void Settle(BasicDeliverEventArgs ea, InboundDisposition disposition, string reason)
        {
            if (reason is not null)
            {
                log.Info($"AMQP Inbound: {disposition}: {reason}");
            }

            lock (channelLock)
            {
                if (!channel.IsOpen)
                {
                    return;
                }

                switch (disposition)
                {
                    case InboundDisposition.Ack:
                        channel.BasicAck(ea.DeliveryTag, false);

                        break;
                    case InboundDisposition.Requeue:
                        channel.BasicNack(ea.DeliveryTag, false, true);

                        break;
                    case InboundDisposition.Drop:
                    default:
                        channel.BasicNack(ea.DeliveryTag, false, false);

                        break;
                }
            }
        }
    }
}