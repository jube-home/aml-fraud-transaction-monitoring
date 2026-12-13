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
using Jube.BackgroundJobs;
using Xunit;

// ReSharper disable once CheckNamespace
namespace Jube.Test.TaskCancellation
{
    [Trait("Category", "Unit")]
    public sealed class JobWakeSignalTests
    {
        private static readonly TimeSpan longDelay = TimeSpan.FromSeconds(30);

        private static string Name()
        {
            return $"test:{Guid.NewGuid():N}";
        }

        [Fact]
        public async Task AWaitWithNoSignalLastsItsDelayAndSaysItWasNotWokenAsync()
        {
            (await JobWakeSignal.WaitAsync(Name(), TimeSpan.FromMilliseconds(20), CancellationToken.None))
                .Should().BeFalse();
        }

        [Fact]
        public async Task ASignalDuringAWaitEndsItAtOnceAsync()
        {
            var name = Name();
            var waiting = JobWakeSignal.WaitAsync(name, longDelay, CancellationToken.None);

            waiting.IsCompleted.Should().BeFalse();

            JobWakeSignal.Signal(name);

            (await waiting.WaitAsync(TimeSpan.FromSeconds(10))).Should().BeTrue();
        }

        [Fact]
        public async Task ASignalBeforeAWaitIsKeptForTheNextWaitOnlyAsync()
        {
            var name = Name();

            JobWakeSignal.Signal(name);

            (await JobWakeSignal.WaitAsync(name, longDelay, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10)))
                .Should().BeTrue();

            (await JobWakeSignal.WaitAsync(name, TimeSpan.FromMilliseconds(20), CancellationToken.None))
                .Should().BeFalse();
        }

        [Fact]
        public async Task OneSignalWakesEveryLoopWaitingOnThatNameAsync()
        {
            var name = Name();
            var first = JobWakeSignal.WaitAsync(name, longDelay, CancellationToken.None);
            var second = JobWakeSignal.WaitAsync(name, longDelay, CancellationToken.None);

            JobWakeSignal.Signal(name);

            (await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(10))).Should().Equal(true, true);
        }

        [Fact]
        public async Task ASignalForOneNameDoesNotWakeAnotherAsync()
        {
            var waiting = JobWakeSignal.WaitAsync(Name(), TimeSpan.FromMilliseconds(100), CancellationToken.None);

            JobWakeSignal.Signal(Name());

            (await waiting).Should().BeFalse();
        }

        [Fact]
        public async Task ACancelledWaitThrowsAsync()
        {
            using var stopping = new CancellationTokenSource();
            var waiting = JobWakeSignal.WaitAsync(Name(), longDelay, stopping.Token);

            await stopping.CancelAsync();

#pragma warning disable VSTHRD003
            await ((Func<Task>)(() => waiting)).Should().ThrowAsync<OperationCanceledException>();
#pragma warning restore VSTHRD003
        }
    }
}