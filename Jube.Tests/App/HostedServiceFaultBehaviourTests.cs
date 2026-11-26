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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App;
using Jube.App.Code;
using Jube.BackgroundJobs;
using Jube.Test.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Jube.Test.App
{
    [Trait("Category", "Unit")]
    public sealed class HostedServiceFaultBehaviourTests
    {
        private readonly BackgroundJobRegistry registry = new();

        private async Task<(IHost Host, IHostApplicationLifetime Lifetime)> StartFaultingHostAsync(
            string? stopsHost)
        {
            var values = new Dictionary<string, string>
            {
                ["RevokedSessionCheckInterval"] = "d",
                ["RevokedSessionCheckIntervalValue"] = "2147483647"
            };

            if (stopsHost != null)
            {
                values["HostedServiceFaultStopsHost"] = stopsHost;
            }

            var environment = TestDynamicEnvironment.Create(values);

            var host = new HostBuilder().ConfigureServices(services =>
            {
                services.Configure<HostOptions>(options =>
                    options.BackgroundServiceExceptionBehavior = Startup.HostedServiceFaultBehaviour(environment));
                services.AddHostedService(_ => new RevokedSessionSweeper(environment, TestLog.NoOp, [], registry));
            }).Build();

            await host.StartAsync();

            return (host, host.Services.GetRequiredService<IHostApplicationLifetime>());
        }

        private async Task WaitForJobToEndAsync()
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);

            while (DateTime.UtcNow < deadline)
            {
                var job = registry.Find("RevokedSessionSweeper:Sweep");

                if (job != null)
                {
                    var peek = job.Sample();

                    if (!peek.Alive)
                    {
                        return;
                    }
                }

                await Task.Delay(50);
            }
        }

        [Theory]
        [InlineData(null)]
        [InlineData("False")]
        [InlineData("false")]
        [InlineData("nonsense")]
        [InlineData("")]
        public void TheDefaultAndAnyUnrecognisedValueLetsAFaultedServiceLeaveTheHostRunning(string? value)
        {
            var values = new Dictionary<string, string>();

            if (value != null)
            {
                values["HostedServiceFaultStopsHost"] = value;
            }

            Startup.HostedServiceFaultBehaviour(TestDynamicEnvironment.Create(values)).Should()
                .Be(BackgroundServiceExceptionBehavior.Ignore);
        }

        [Theory]
        [InlineData("True")]
        [InlineData("true")]
        public void TrueRestoresTheFrameworkBehaviourOfStoppingTheHost(string value)
        {
            Startup.HostedServiceFaultBehaviour(TestDynamicEnvironment.Create(new Dictionary<string, string>
                { ["HostedServiceFaultStopsHost"] = value })).Should().Be(BackgroundServiceExceptionBehavior.StopHost);
        }

        [Fact]
        public async Task AHostedServiceThatThrowsDoesNotStopTheHostByDefaultAndItsJobShowsDeadWithACategoryAsync()
        {
            var (host, lifetime) = await StartFaultingHostAsync(null);

            using (host)
            {
                await WaitForJobToEndAsync();
                await Task.Delay(1500);

                lifetime.ApplicationStopping.IsCancellationRequested.Should().BeFalse(
                    "a peripheral job dying must not take transaction scoring down with it");

                var sample = registry.Find("RevokedSessionSweeper:Sweep")!.Sample();

                sample.Alive.Should().BeFalse();
                sample.EndedUnexpectedly.Should().BeTrue();
                sample.LastError.Should().MatchRegex(@"^Unexpected \(ref [0-9a-f]{8}\)$");

                await host.StopAsync();
            }
        }

        [Fact]
        public async Task WithHostedServiceFaultStopsHostTrueAFaultingServiceStopsTheHostAsync()
        {
            var (host, lifetime) = await StartFaultingHostAsync("True");

            using (host)
            {
                var deadline = DateTime.UtcNow.AddSeconds(30);

                while (!lifetime.ApplicationStopping.IsCancellationRequested && DateTime.UtcNow < deadline)
                {
                    await Task.Delay(50);
                }

                lifetime.ApplicationStopping.IsCancellationRequested.Should().BeTrue();
                registry.Find("RevokedSessionSweeper:Sweep")!.Sample().Alive.Should().BeFalse();
            }
        }
    }
}
