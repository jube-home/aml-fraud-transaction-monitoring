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
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.DynamicEnvironment.Logging;
using Jube.DynamicEnvironment.Logging.Models;
using Jube.Engine.BackgroundTasks.Context;
using Jube.Engine.BackgroundTasks.TaskStarters;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Engine.BackgroundTasks
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ApplicationLogEntryStarterTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task EntriesCapturedAfterTheLastFlushAreFlushedWhenTheHostStopsAsync()
        {
            var marker = $"final-flush-{Guid.NewGuid():N}";
            var provider = new CancellationTokenProvider();
            var context = new Context();
            context.Services.Log = TestLog.NoOp;
            context.Services.DynamicEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                { ["ConnectionString"] = fx.ConnectionString });
            context.Services.TaskCoordinator = new TaskCoordinator(provider);

            var starter = new ApplicationLogEntryStarter(context);
            var running = starter.StartAsync();

            await Task.Delay(TimeSpan.FromSeconds(1));

            ApplicationLogCapture.Enqueue(new ApplicationLogCaptureRecord(DateTime.UtcNow, "WARN", "Test", "1", marker,
                null));

            provider.Cancel();
            await running.WaitAsync(TimeSpan.FromSeconds(30));

            await using var dbContext = fx.GetDbContext();

            try
            {
                (await dbContext.ApplicationLogEntry.CountAsync(w => w.Message == marker)).Should().Be(1);
            }
            finally
            {
                await dbContext.ApplicationLogEntry.Where(w => w.Message == marker).DeleteAsync();
            }
        }
    }
}
