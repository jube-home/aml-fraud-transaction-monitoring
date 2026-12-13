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
using Jube.BackgroundJobs.PlatformHold;
using Jube.Cache.Orchestrator.Models;
using Jube.Engine.Observability.RespHighAvailability;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class RespOrchestratorRowWriterHoldTests : IDisposable
    {
        private const string Name = "RespOrchestratorRowWriterTask";

        public RespOrchestratorRowWriterHoldTests()
        {
            PlatformHoldGate.Reset();
        }

        public void Dispose()
        {
            PlatformHoldGate.Reset();
        }

        [Fact]
        public async Task NothingIsDrainedOrWrittenWhileHeldAndTheLoopEndsOnCancellationAsync()
        {
            var reads = 0;
            var writer = new RespOrchestratorRowWriter(() =>
                {
                    // ReSharper disable once AccessToModifiedClosure
                    Interlocked.Increment(ref reads);

                    return null!;
                }, () => [], () => new RespOrchestratorSettings(), () => null!, TestLog.NoOp,
                new BackgroundJobRegistry(), () =>
                {
                    Interlocked.Increment(ref reads);

                    return [];
                });

            PlatformHoldGate.Set(true);

            using var stopping = new CancellationTokenSource();
            var loop = writer.StartAsync(stopping.Token);
            var deadline = DateTime.UtcNow.AddSeconds(30);

            while (PlatformHoldGate.ParkedUnder(Name) == 0 && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10, CancellationToken.None);
            }

            PlatformHoldGate.ParkedUnder(Name).Should().Be(1);
            Volatile.Read(ref reads).Should().Be(0);

            await stopping.CancelAsync();
            await loop.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);
        }
    }
}
