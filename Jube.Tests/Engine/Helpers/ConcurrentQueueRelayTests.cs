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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.Helpers;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Engine.Helpers
{
    [Trait("Category", "Unit")]
    public sealed class ConcurrentQueueRelayTests
    {
        [Fact]
        public async Task ItemsStillQueuedWhenTheHostStopsAreDispatchedUnderAnUncancelledDrainTokenAsync()
        {
            var queue = new ConcurrentQueue<int>(Enumerable.Range(1, 5));
            var dispatched = new List<int>();
            using var stopping = new CancellationTokenSource();
            await stopping.CancelAsync();

            await ConcurrentQueueRelay.RunAsync(queue, stopping.Token, "test", TestLog.NoOp, (item, token) =>
            {
                token.ThrowIfCancellationRequested();
                dispatched.Add(item);

                return Task.CompletedTask;
            }, TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(10));

            dispatched.Should().Equal(1, 2, 3, 4, 5);
            queue.Should().BeEmpty();
        }

        [Fact]
        public async Task AStopDuringAnIdleWaitStillDispatchesWhatIsQueuedAsync()
        {
            var queue = new ConcurrentQueue<int>();
            var dispatched = new List<int>();
            using var stopping = new CancellationTokenSource();

            var relay = ConcurrentQueueRelay.RunAsync(queue, stopping.Token, "test", TestLog.NoOp, (item, token) =>
            {
                token.ThrowIfCancellationRequested();
                dispatched.Add(item);

                return Task.CompletedTask;
            }, TimeSpan.FromSeconds(30), TimeSpan.FromHours(1));

            await Task.Delay(100);
            queue.Enqueue(7);
            await stopping.CancelAsync();
            await relay.WaitAsync(TimeSpan.FromSeconds(20));

            dispatched.Should().Equal(7);
        }

        [Fact]
        public async Task WhenTheDrainTimeRunsOutTheCountOfUndispatchedItemsIsLoggedAsAWarningAsync()
        {
            var queue = new ConcurrentQueue<int>(Enumerable.Range(1, 4));
            var log = new TestLog();
            using var stopping = new CancellationTokenSource();
            await stopping.CancelAsync();

            await ConcurrentQueueRelay.RunAsync(queue, stopping.Token, "test", log,
                (item, token) => Task.Delay(Timeout.Infinite, token), TimeSpan.FromMilliseconds(100),
                TimeSpan.FromMilliseconds(10));

            log.Entries.Should().ContainSingle(e => e.Level == "WARN" && e.Message.Contains("3 item(s) still undispatched"));
            queue.Count.Should().Be(3);
        }
    }
}
