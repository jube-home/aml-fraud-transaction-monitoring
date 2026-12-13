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

namespace Jube.Test.Audit.Workers.Helpers
{
    [Trait("Category", "Unit")]
    public sealed class JobWakeSignalAuditTests
    {
        [Fact]
        public async Task SignalsGivenBeforeAnyWaiterCollapseIntoOneImmediateWakeAsync()
        {
            var name = $"ZzAuditWake{Guid.NewGuid():N}";
            JobWakeSignal.Signal(name);
            JobWakeSignal.Signal(name);
            JobWakeSignal.Signal(name);

            (await JobWakeSignal.WaitAsync(name, TimeSpan.FromHours(1), CancellationToken.None)).Should().BeTrue();
            (await JobWakeSignal.WaitAsync(name, TimeSpan.FromMilliseconds(20), CancellationToken.None)).Should()
                .BeFalse();
        }

        [Fact]
        public async Task APendingSignalWithACancelledTokenThrowsInsteadOfWakingAsync()
        {
            var name = $"ZzAuditWake{Guid.NewGuid():N}";
            using var cancelled = new CancellationTokenSource();
            await cancelled.CancelAsync();
            JobWakeSignal.Signal(name);

            // ReSharper disable once AccessToDisposedClosure
            var act = () => JobWakeSignal.WaitAsync(name, TimeSpan.FromHours(1), cancelled.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
        }
    }
}
