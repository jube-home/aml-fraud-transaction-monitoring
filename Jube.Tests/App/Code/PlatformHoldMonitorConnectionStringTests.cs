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
using Jube.App.Code;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Context;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Service")]
    [Collection("PlatformHoldGate")]
    public sealed class PlatformHoldMonitorConnectionStringTests : IAsyncLifetime
    {
        private readonly string connectionString = new DatabaseFixture().ConnectionString;
        private readonly string instance = "ZzTestMonitorSwitch" + Guid.NewGuid().ToString("N");
        private PlatformHoldRowLock rowLock = null!;

        public async Task InitializeAsync()
        {
            PlatformHoldGate.Reset();
            rowLock = await PlatformHoldRowLock.EnterAsync(connectionString);
        }

        public async Task DisposeAsync()
        {
            PlatformHoldGate.Reset();

            await using (var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString))
            {
                await dbContext.PlatformHoldNode.Where(w => w.Instance == instance).DeleteAsync();
            }

            await rowLock.DisposeAsync();
        }

        private async Task<int> NodeRowsAsync()
        {
            await using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);

            return await dbContext.PlatformHoldNode.CountAsync(w => w.Instance == instance);
        }

        [Fact]
        public async Task ANewConnectionStringMakesTheMonitorWriteItsUnchangedReportOnceMoreAsync()
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = connectionString
            });

            var monitor = new PlatformHoldMonitor(environment, TestLog.NoOp, new BackgroundJobRegistry(), () => 0);

            (await monitor.PollOnceAsync(instance)).Should().BeTrue();
            (await monitor.PollOnceAsync(instance)).Should().BeFalse("nothing changed");

            await using (var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString))
            {
                await dbContext.PlatformHoldNode.Where(w => w.Instance == instance).DeleteAsync();
            }

            (await monitor.PollOnceAsync(instance)).Should()
                .BeFalse("the same connection string and the same report write nothing");
            (await NodeRowsAsync()).Should().Be(0);

            environment.Apply(new Dictionary<string, string>
            {
                ["ConnectionString"] = connectionString.TrimEnd(';') + ";Application Name=ZzTestMonitorSwitch"
            });

            (await monitor.PollOnceAsync(instance)).Should()
                .BeTrue("a node pointed at a new database writes its row there once");
            (await NodeRowsAsync()).Should().Be(1);
            (await monitor.PollOnceAsync(instance)).Should().BeFalse("and then only when the report changes");
        }
    }
}