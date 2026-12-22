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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.AskJoobyConversation;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "Unit")]
    [Collection("WallClock")]
    public sealed class SubStreamLeaseTests
    {
        [Fact]
        public async Task AStreamWithNoMoveInFlightClosesAtOnceAsync()
        {
            var stream = new SubStreamLeaseProbe();
            var outcome = new SubAgentOutcome();
            var lease = new SubStreamLease(stream, outcome, TestLog.NoOp, "test")
            {
                Pending = Task.FromResult(false)
            };

            await lease.DisposeAsync();

            stream.Disposed.IsCompleted.Should().BeTrue();
            outcome.Abandoned.Should().BeFalse();
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AnAbandonedStreamClosesOnlyAfterItsMoveHasEndedAsync(bool fails)
        {
            var move = new TaskCompletionSource<bool>();
            var stream = new SubStreamLeaseProbe();
            var outcome = new SubAgentOutcome();
            var lease = new SubStreamLease(stream, outcome, TestLog.NoOp, "test") { Pending = move.Task };

            await lease.DisposeAsync();

            outcome.Abandoned.Should().BeTrue();
            outcome.Drained.IsCompleted.Should().BeFalse("the move is still in flight");
            stream.Disposed.IsCompleted.Should().BeFalse();

            if (fails)
            {
                move.SetException(new InvalidOperationException("the run failed"));
            }
            else
            {
                move.SetResult(false);
            }

            await outcome.Drained.WaitAsync(TimeSpan.FromSeconds(30));

            stream.Disposed.IsCompleted.Should().BeTrue();
        }
    }
}
