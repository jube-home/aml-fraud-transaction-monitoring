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
using FluentAssertions;
using Jube.Service.Query.JobCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.Transient;
using Xunit;

namespace Jube.Test.Service.Query.JobCancellation
{
    [Trait("Category", "Unit")]
    public sealed class CancellableJobHeartbeatTests
    {
        private static readonly TimeSpan fast = TimeSpan.FromMilliseconds(20);

        [Fact]
        public async Task TheTokenIsCancelledOnceTheCancelCheckReportsARequestAsync()
        {
            var requested = false;

            await using var heartbeat = new CancellableJobHeartbeat(TestLog.NoOp, "test", fast, CancellationToken.None,
                // ReSharper disable once AccessToModifiedClosure
                _ => Task.CompletedTask, _ => Task.FromResult(requested));

            heartbeat.Token.IsCancellationRequested.Should().BeFalse();

            requested = true;

            // ReSharper disable once AccessToDisposedClosure
            await TransientStep.HoldsAsync(() => heartbeat.Token.IsCancellationRequested, TimeSpan.FromSeconds(30));

            heartbeat.Token.IsCancellationRequested.Should().BeTrue();
            heartbeat.CancelRequested.Should().BeTrue();
        }

        [Fact]
        public async Task TheNodeTokenCancelsTheTokenWithoutMarkingARequestAsync()
        {
            using var node = new CancellationTokenSource();

            await using var heartbeat = new CancellableJobHeartbeat(TestLog.NoOp, "test", fast, node.Token,
                _ => Task.CompletedTask, _ => Task.FromResult(false));

            await node.CancelAsync();

            heartbeat.Token.IsCancellationRequested.Should().BeTrue();
            heartbeat.CancelRequested.Should().BeFalse();
        }

        [Fact]
        public async Task TheBeatRunsRepeatedlyAndAFailingBeatDoesNotStopItAsync()
        {
            var beats = 0;

            await using (var heartbeat = new CancellableJobHeartbeat(TestLog.NoOp, "test", fast, CancellationToken.None,
                             _ =>
                             {
                                 Interlocked.Increment(ref beats);

                                 throw new InvalidOperationException("boom");
                             }, _ => Task.FromResult(false)))
            {
                await Task.Delay(TimeSpan.FromSeconds(1));
                await TransientStep.HoldsAsync(() => Volatile.Read(ref beats) > 2, TimeSpan.FromSeconds(30));

                heartbeat.Token.IsCancellationRequested.Should().BeFalse();
            }

            beats.Should().BeGreaterThan(2);
        }

        [Fact]
        public async Task DisposingStopsTheBeatAsync()
        {
            var beats = 0;
            var heartbeat = new CancellableJobHeartbeat(TestLog.NoOp, "test", fast, CancellationToken.None,
                _ =>
                {
                    Interlocked.Increment(ref beats);

                    return Task.CompletedTask;
                }, _ => Task.FromResult(false));

            await Task.Delay(200);
            await heartbeat.DisposeAsync();

            var after = beats;

            await Task.Delay(300);

            beats.Should().Be(after);
        }
    }
}