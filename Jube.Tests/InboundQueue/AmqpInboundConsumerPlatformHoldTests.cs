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
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Engine.InboundQueue;
using Jube.Engine.InboundQueue.Models;
using Jube.Test.Infrastructure;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Xunit;

namespace Jube.Test.InboundQueue
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class AmqpInboundConsumerPlatformHoldTests : IDisposable
    {
        private static readonly Guid model = Guid.NewGuid();
        private readonly CancellationTokenSource cancellation = new();

        public AmqpInboundConsumerPlatformHoldTests()
        {
            PlatformHoldGate.Reset();
            PlatformHoldShutdown.Reset();
        }

        public void Dispose()
        {
            cancellation.Cancel();
            cancellation.Dispose();
            PlatformHoldGate.Reset();
            PlatformHoldShutdown.Reset();
        }

        private AmqpInboundConsumer Create(IModel channel,
            Func<Guid, byte[], CancellationToken, Task<bool>>? invoke = null)
        {
            return new AmqpInboundConsumer(channel, TestLog.NoOp, "jube-test", false, 10, () => true,
                _ => InboundModelState.Ready, invoke ?? ((_, _, _) => Task.FromResult(true)), cancellation.Token, 100);
        }

        private static async Task UntilAsync(Func<bool> condition)
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);

            while (!condition())
            {
                if (DateTime.UtcNow > deadline)
                {
                    throw new TimeoutException("The condition was not met.");
                }

                await Task.Delay(10, CancellationToken.None);
            }
        }

        private static void Deliver(FakeAmqpChannel fake, ulong tag)
        {
            var consumer = (EventingBasicConsumer)fake.Consumers.Last();

            var properties = FakeBasicProperties.Create(new Dictionary<string, object>
                { [AmqpInboundConsumer.ModelHeader] = Encoding.UTF8.GetBytes(model.ToString()) });

            consumer.HandleBasicDeliver("tag", tag, false, "", "jube-test", properties,
                "{}"u8.ToArray());
        }

        [Fact]
        public async Task StartingWhileHeldDoesNotConsumeUntilTheReleaseAsync()
        {
            var (channel, fake) = FakeAmqpChannel.Create();

            PlatformHoldGate.Set(true);

            var consumer = Create(channel);
            consumer.Start();

            try
            {
                fake.Consumers.Should().BeEmpty();

                PlatformHoldGate.Set(false);

                await UntilAsync(() => fake.Consumers.Count == 1);
            }
            finally
            {
                await consumer.StopAsync();
            }
        }

        [Fact]
        public async Task AHoldCancelsTheConsumerAndTheReleaseConsumesAgainLeavingMessagesInTheBrokerAsync()
        {
            var (channel, fake) = FakeAmqpChannel.Create();
            var consumer = Create(channel);

            consumer.Start();

            try
            {
                fake.Consumers.Should().ContainSingle();

                PlatformHoldGate.Set(true);
                await UntilAsync(() => fake.Cancelled.Count == 1);

                fake.Consumers.Should().ContainSingle();

                PlatformHoldGate.Set(false);
                await UntilAsync(() => fake.Consumers.Count == 2);

                fake.Cancelled.Should().ContainSingle();
                fake.Consumers.Distinct().Should().HaveCount(2);
            }
            finally
            {
                await consumer.StopAsync();
            }
        }

        [Fact]
        public async Task StoppingWhileHeldDoesNotWaitForHandlersParkedAtTheGateAsync()
        {
            var (channel, fake) = FakeAmqpChannel.Create();
            var entered = new TaskCompletionSource();

            var consumer = Create(channel, async (_, _, token) =>
            {
                entered.TrySetResult();
                await PlatformHoldGate.WaitAsync("AmqpInboundProbe", token);

                return true;
            });

            consumer.Start();

            PlatformHoldGate.Set(true);
            await UntilAsync(() => fake.Cancelled.Count == 1);

            Deliver(fake, 1);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(30));
            await UntilAsync(() => PlatformHoldGate.ParkedUnder("AmqpInboundProbe") == 1);

            await consumer.StopAsync().WaitAsync(TimeSpan.FromSeconds(30));

            fake.Acks.Should().Be(0);
            fake.Nacks.Should().Be(0);
            PlatformHoldGate.ParkedUnder("AmqpInboundProbe").Should().Be(1);

            PlatformHoldGate.Set(false);
            await UntilAsync(() => fake.Acks == 1);
        }

        [Fact]
        public async Task StoppingWhenNotHeldStillWaitsForAnInFlightHandlerAsync()
        {
            var (channel, fake) = FakeAmqpChannel.Create();
            var entered = new TaskCompletionSource();
            var finish = new TaskCompletionSource();

            var consumer = Create(channel, async (_, _, _) =>
            {
                entered.TrySetResult();
#pragma warning disable VSTHRD003
                await finish.Task;
#pragma warning restore VSTHRD003

                return true;
            });

            consumer.Start();
            Deliver(fake, 1);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(30));

            var stopping = consumer.StopAsync();

            await Task.Delay(300);
            stopping.IsCompleted.Should().BeFalse();

            finish.SetResult();
            await stopping.WaitAsync(TimeSpan.FromSeconds(30));

            fake.Acks.Should().Be(1);
        }

        [Fact]
        public async Task StoppingCancelsTheConsumerOnceAndLaterHoldsDoNotConsumeAgainAsync()
        {
            var (channel, fake) = FakeAmqpChannel.Create();
            var consumer = Create(channel);

            consumer.Start();
            await consumer.StopAsync();

            PlatformHoldGate.Set(true);
            PlatformHoldGate.Set(false);

            await Task.Delay(200);

            fake.Cancelled.Should().ContainSingle();
            fake.Consumers.Should().ContainSingle();
        }
    }
}