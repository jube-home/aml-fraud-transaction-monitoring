/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.App.Code.Models;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Engine.BackgroundTasks.TaskStarters.QueueWork;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Jube.Test.RespMessageQueue.Models;
using Xunit;

namespace Jube.Test.Engine.Helpers
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class RespMessageQueuePlatformHoldDrainTests : IDisposable
    {
        private static readonly TimeSpan patience = TimeSpan.FromSeconds(30);

        public RespMessageQueuePlatformHoldDrainTests()
        {
            PlatformHoldGate.Reset();
        }

        public void Dispose()
        {
            PlatformHoldGate.Reset();
        }

        [RespTheory]
        [InlineData(RespMessageQueueName.Archive, false, false)]
        [InlineData(RespMessageQueueName.Case, false, false)]
        [InlineData(RespMessageQueueName.ActivationWatcher, false, false)]
        [InlineData(RespMessageQueueName.AsyncInvoke, true, false)]
        [InlineData(RespMessageQueueName.Archive, false, true)]
        [InlineData(RespMessageQueueName.AsyncInvoke, true, true)]
        public async Task AHeldConsumerReportsNothingInFlightAndStaysSoWithABacklogAsync(
            RespMessageQueueName name, bool parksInsideTheRun, bool failing)
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var queue = new RespMessageQueue<TestQueueMessage>(name, host.Connection, () => [owner]);

            for (var i = 0; i < 20; i++)
            {
                await queue.EnqueueAsync(owner, new TestQueueMessage(i, "drain"), CancellationToken.None);
            }

            var jobs = new BackgroundJobRegistry();
            var job = jobs.Register("ZzTestDrain" + name);
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["RespMessageQueueBackoffMaximumSeconds"] = "1"
            });
            var monitor = new PlatformHoldMonitor(environment, TestLog.NoOp, jobs, () => 0);
            var working = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var carryOn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var stopping = new CancellationTokenSource();

            var relay = RespMessageQueueJobRelay.RunAsync(queue, 2, job, async (_, token) =>
            {
                working.TrySetResult();
                await carryOn.Task.WaitAsync(token);

                if (parksInsideTheRun)
                {
                    // ReSharper disable once AccessToDisposedClosure
                    await PlatformHoldGate.WaitWithinRunAsync("ZzTestDrainInvoke", stopping.Token);
                }

                if (failing)
                {
                    throw new TimeoutException("the store is down");
                }
            }, environment, "ZzTestDrain" + name, TestLog.NoOp, stopping.Token);

            await working.Task.WaitAsync(patience, CancellationToken.None);
            PlatformHoldGate.Set(true);

            monitor.Build(1, true).JobsRunning.Should().Be(1, "a batch is being worked");

            carryOn.SetResult();

            var deadline = DateTime.UtcNow + patience;

            while (!monitor.Build(1, true).Quiesced)
            {
                DateTime.UtcNow.Should().BeBefore(deadline, "the held consumer should drain");
                await Task.Delay(20, CancellationToken.None);
            }

            for (var i = 0; i < 40; i++)
            {
                monitor.Build(1, true).Should().Be(new PlatformHoldNodeReport(1, true, 0, 0, 0));
                await Task.Delay(50, CancellationToken.None);
            }

            (await queue.CountAsync(owner, CancellationToken.None)).Should().BeGreaterThan(0);

            await stopping.CancelAsync();
            PlatformHoldGate.Set(false);

            try
            {
                await relay.WaitAsync(patience, CancellationToken.None);
            }
            // codeql[cs/empty-catch-block]
            catch (OperationCanceledException)
            {
            }

            await RespHashSnapshot.DeleteAsync(host.CacheService.ConnectionMultiplexer,
                $"Mq:{{{owner.TenantRegistryId}:");
        }
    }
}