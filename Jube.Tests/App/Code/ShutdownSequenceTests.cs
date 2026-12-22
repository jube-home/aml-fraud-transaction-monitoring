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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.App.Middlewares;
using Jube.BackgroundJobs.PlatformHold;
using Jube.TaskCancellation;
using Jube.TaskCancellation.Models;
using Jube.Test.Infrastructure;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class ShutdownSequenceTests : IDisposable
    {
        public ShutdownSequenceTests()
        {
            PlatformHoldGate.Reset();
        }

        public void Dispose()
        {
            PlatformHoldGate.Reset();
        }

        [Fact]
        public async Task TheStoppingSignalIsActedOnBeforeTheHostStopsAndBeforeOtherTasksAreCancelledAsync()
        {
            var provider = new CancellationTokenProvider();
            var coordinator = new TaskCoordinator(provider);
            var order = new List<string>();

            var yielding = coordinator.RunUntilStoppingAsync("Yielding", async token =>
            {
                await Task.Delay(Timeout.Infinite, token).ContinueWith(_ => { }, CancellationToken.None,
                    TaskContinuationOptions.None, TaskScheduler.Default);

                lock (order)
                {
                    order.Add("yielded");
                }
            });

            var ordinary = coordinator.RunAsync("Ordinary", token => Task.Delay(Timeout.Infinite, token));

            await new ShutdownSequence(coordinator, provider, TestLog.NoOp).RunAsync(
                new ShutdownBudget(TimeSpan.FromSeconds(30)), _ =>
                {
                    lock (order)
                    {
                        order.Add(provider.Token.IsCancellationRequested ? "host after cancel" : "host");
                    }

                    return Task.CompletedTask;
                }, CancellationToken.None);

            order.Should().Equal("yielded", "host");
            yielding.IsCompletedSuccessfully.Should().BeTrue();
            ordinary.IsCanceled.Should().BeTrue();
            coordinator.BackgroundJobs.All.Select(s => s.Sample()).Should()
                .OnlyContain(o => o.Workers == 0 && !o.EndedUnexpectedly);
        }

        [Fact]
        public async Task WorkThatIgnoresCancellationIsAbandonedWithinTheBudgetAndNamedAsync()
        {
            var provider = new CancellationTokenProvider();
            var coordinator = new TaskCoordinator(provider);
            var log = new TestLog();
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var context = new DefaultHttpContext
            {
                Request = { Method = "GET", Path = "/api/ZzHangingProbe" }
            };

            var request = new RequestTrackingMiddleware(_ =>
            {
                entered.SetResult();

#pragma warning disable VSTHRD003
                return release.Task;
#pragma warning restore VSTHRD003
            }).InvokeAsync(context);

            await entered.Task;
#pragma warning disable VSTHRD003
            _ = coordinator.RunAsync("ZzIgnoresCancellation", _ => release.Task);
#pragma warning restore VSTHRD003
            using var abandon = new CancellationTokenSource();
            var started = DateTime.UtcNow;

            await new ShutdownSequence(coordinator, provider, log).RunAsync(
                    new ShutdownBudget(TimeSpan.FromSeconds(3)),
#pragma warning disable VSTHRD003
                    _ => release.Task, abandon.Token)
#pragma warning restore VSTHRD003
                .WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

            (DateTime.UtcNow - started).Should().BeGreaterThanOrEqualTo(TimeSpan.FromSeconds(2.5));

            var warnings = log.Entries.Where(w => w.Level == "WARN").Select(s => s.Message).ToList();
            warnings.Should().Contain(w => w.Contains("GET /api/ZzHangingProbe"));
            warnings.Should().Contain(w => w.Contains("ZzIgnoresCancellation") && w.Contains("HostStop"));

            release.SetResult();
            await request;
            RequestTrackingMiddleware.InFlight().Should().NotContain("GET /api/ZzHangingProbe");
        }
    }
}