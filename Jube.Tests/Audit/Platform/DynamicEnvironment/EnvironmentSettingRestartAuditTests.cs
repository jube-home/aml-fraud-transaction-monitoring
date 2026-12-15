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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Service.EnvironmentSettingRefresh;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.Audit.Platform.DynamicEnvironment
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class EnvironmentSettingRestartAuditTests : IAsyncLifetime
    {
        private const string Key = "PasswordAttempts";
        private readonly DatabaseFixture fx = new();
        private readonly string instance = "ZzTestRestart" + Guid.NewGuid().ToString("N");

        public Task InitializeAsync()
        {
            PlatformHoldGate.Reset();

            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var db = fx.GetDbContext();
            await db.EnvironmentSettingVersion.Where(w => w.Instance == instance).DeleteAsync();
            await db.EnvironmentSetting.Where(w => w.Instance == instance).DeleteAsync();
        }

        private Jube.DynamicEnvironment.DynamicEnvironment Cold()
        {
            return TestDynamicEnvironment.Create(new Dictionary<string, string>
                { ["ConnectionString"] = fx.ConnectionString });
        }

        [Fact]
        public async Task AStoredOverrideIsAppliedByANewEnvironmentAfterARestartAndWithdrawnAgainAsync()
        {
            await new DynamicEnvironmentRefreshService(Cold(), TestLog.NoOp, null!).RefreshOnceAsync(instance);

            await using (var db = fx.GetDbContext())
            {
                await db.EnvironmentSetting.Where(w => w.Instance == instance && w.Key == Key)
                    .Set(s => s.OverrideValue, "7").Set(s => s.Version, 1).UpdateAsync();
            }

            var restarted = Cold();
            restarted.AppSettings(Key).Should().Be("3");
            var service = new DynamicEnvironmentRefreshService(restarted, TestLog.NoOp, null!);

            (await service.RefreshOnceAsync(instance)).Should().Be(1);
            restarted.AppSettings(Key).Should().Be("7");
            restarted.AppSettings("JWTKey").Should().NotBeNullOrEmpty();

            await using (var db = fx.GetDbContext())
            {
                await db.EnvironmentSetting.Where(w => w.Instance == instance && w.Key == Key)
                    .Set(s => s.OverrideValue, (string?)null).Set(s => s.Version, 2).UpdateAsync();
            }

            await service.RefreshOnceAsync(instance);

            restarted.AppSettings(Key).Should().Be("3");
        }
    }
}