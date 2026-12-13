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
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessEngineReadyWaitTests
    {
        private static readonly TimeSpan quickly = TimeSpan.FromMilliseconds(10);

        [Fact]
        public Task WaitingEndsOnceTheEngineAnswersAsync()
        {
            var engine = new RecordingProcessEngine { HealthThrows = true };
            var waiting = new ProcessEngineReadyWait(engine, TestLog.NoOp, quickly)
                .WaitAsync(CancellationToken.None);

            waiting.IsCompleted.Should().BeFalse();

            engine.HealthThrows = false;

            return waiting.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);
        }

        [Fact]
        public async Task AnUnreachableEngineHoldsUntilCancelledAsync()
        {
            var engine = new RecordingProcessEngine { Health = new EngineHealth(false, false, null, "down") };
            using var stopping = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

            // ReSharper disable once AccessToDisposedClosure
            var waiting = () => new ProcessEngineReadyWait(engine, TestLog.NoOp, quickly).WaitAsync(stopping.Token);

            await waiting.Should().ThrowAsync<OperationCanceledException>();
        }
    }
}
