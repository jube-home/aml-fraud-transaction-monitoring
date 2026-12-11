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
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Service.EnvironmentSettingRefresh;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class DynamicEnvironmentRefreshServiceTests : IAsyncLifetime
    {
        private const string Key = "WaitFirstResponder";
        private readonly DatabaseFixture fx = new();
        private readonly string instance = "ZzTestRefresh" + Guid.NewGuid().ToString("N");

        public Task InitializeAsync()
        {
            PlatformHoldGate.Reset();

            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            PlatformHoldGate.Reset();

            await using var dbContext = fx.GetDbContext();

            await dbContext.EnvironmentSettingVersion.Where(w => w.Instance == instance).DeleteAsync();
            await dbContext.EnvironmentSetting.Where(w => w.Instance == instance).DeleteAsync();

            var host = System.Net.Dns.GetHostName();

            await dbContext.EnvironmentSettingVersion.Where(w => w.Instance == host && w.Key == Key).DeleteAsync();
            await dbContext.EnvironmentSetting.Where(w => w.Instance == host).DeleteAsync();
        }

        [Fact]
        public async Task TheFirstRefreshSeedsEveryKeyAndALaterOneAppliesAndClearsAnOverrideAsync()
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString
            });

            var service = new DynamicEnvironmentRefreshService(environment, TestLog.NoOp, null!);

            var seeded = await service.RefreshOnceAsync(instance);

            seeded.Should().Be(Jube.DynamicEnvironment.DynamicEnvironment.RegisteredKeys.Count);

            (await service.RefreshOnceAsync(instance)).Should().Be(0);

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.EnvironmentSetting.Where(w => w.Instance == instance && w.Key == Key)
                    .Set(s => s.OverrideValue, "7").Set(s => s.Version, 1).UpdateAsync();
            }

            (await service.RefreshOnceAsync(instance)).Should().Be(1);
            environment.AppSettings(Key).Should().Be("7");

            await using (var dbContext = fx.GetDbContext())
            {
                var row = await dbContext.EnvironmentSetting.SingleAsync(w => w.Instance == instance && w.Key == Key);
                row.Value.Should().Be("7");
                row.SourceId.Should().Be(3);

                await dbContext.EnvironmentSetting.Where(w => w.Instance == instance && w.Key == Key)
                    .Set(s => s.OverrideValue, (string?)null).Set(s => s.Version, 2).UpdateAsync();
            }

            await service.RefreshOnceAsync(instance);

            environment.AppSettings(Key).Should().Be("2000");
        }

        [Fact]
        public async Task TheRefreshKeepsRunningWhileThePlatformIsHeldAndEndsWhenItsTokenIsCancelledAsync()
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString,
                ["EnvironmentSettingRefreshSeconds"] = "1"
            });
            var registry = new BackgroundJobRegistry();
            var job = registry.Register("DynamicEnvironmentRefreshService:Refresh");
            using var stop = new CancellationTokenSource();

            PlatformHoldGate.Set(true);

            var running = new DynamicEnvironmentRefreshService(environment, TestLog.NoOp, registry)
                .StartAsync(stop.Token);
            var deadline = DateTime.UtcNow.AddSeconds(30);
            long runs = 0;
            long failures = 0;

            while (runs < 2 && DateTime.UtcNow < deadline && !running.IsCompleted)
            {
                await Task.Delay(100, CancellationToken.None);

                var sample = job.Sample();
                runs += sample.Runs;
                failures += sample.Failures;
            }

            await stop.CancelAsync();

            var act = () => running.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

            await act.Should().ThrowAsync<OperationCanceledException>();
            runs.Should().BeGreaterThanOrEqualTo(2);
            failures.Should().Be(0);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-1")]
        public async Task AnIntervalOfZeroOrLessReturnsWithoutARunAsync(string seconds)
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString,
                ["EnvironmentSettingRefreshSeconds"] = seconds
            });
            var registry = new BackgroundJobRegistry();

            await new DynamicEnvironmentRefreshService(environment, TestLog.NoOp, registry)
                .StartAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

            registry.Register("DynamicEnvironmentRefreshService:Refresh").Sample().Runs.Should().Be(0);
        }
    }
}
