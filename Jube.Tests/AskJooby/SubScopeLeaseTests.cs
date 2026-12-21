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
    public sealed class SubScopeLeaseTests
    {
        [Fact]
        public async Task AnAbandonedRunKeepsItsScopeUntilTheStreamHasDrainedAsync()
        {
            var drained = new TaskCompletionSource();
            var scope = new SubScopeLeaseProbe();
            var lease = new SubScopeLease(scope,
                new SubAgentOutcome { Abandoned = true, Drained = drained.Task }, TestLog.NoOp);

            await lease.DisposeAsync();

            scope.Disposed.IsCompleted.Should().BeFalse("the abandoned stream is still using the scope");

            drained.SetResult();

            await scope.Disposed.WaitAsync(TimeSpan.FromSeconds(30));
        }

        [Fact]
        public async Task ARunThatWasNotAbandonedClosesItsScopeAtOnceAsync()
        {
            var scope = new SubScopeLeaseProbe();
            var lease = new SubScopeLease(scope, new SubAgentOutcome(), TestLog.NoOp);

            await lease.DisposeAsync();

            scope.Disposed.IsCompleted.Should().BeTrue();
        }
    }
}