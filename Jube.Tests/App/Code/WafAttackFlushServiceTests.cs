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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code.Waf;
using Jube.App.Code.Waf.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class WafAttackFlushServiceTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task AttacksCapturedBeforeTheJobIsCancelledAreFlushedByTheFinalFlushAsync()
        {
            var route = $"/waf-final-flush/{Guid.NewGuid():N}";

            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString,
                ["WafEnabled"] = "True",
                ["WafFlushInterval"] = "h",
                ["WafFlushIntervalValue"] = "1"
            });

            WafAttackCapture.Enqueue(new WafAttackCaptureEntry
            {
                CreatedDate = DateTime.UtcNow, Transport = "http", Route = route, Method = "GET",
                RemoteIp = "127.0.0.1", UserName = "test", SignatureId = 1, SignatureName = "test",
                Category = "test", MatchedField = "q", MatchedValue = "x", Action = "Logged",
                CorrelationId = Guid.NewGuid().ToString()
            });

            var service = new WafAttackFlushService(environment, TestLog.NoOp,
                new Jube.BackgroundJobs.BackgroundJobRegistry());
            using var drained = new CancellationTokenSource();

            var running = service.StartAsync(drained.Token);
            await drained.CancelAsync();
            await running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            running.IsCanceled.Should().BeTrue();

            await using var dbContext = fx.GetDbContext();

            try
            {
                // ReSharper disable once MethodSupportsCancellation
                (await dbContext.WafAttack.CountAsync(w => w.Route == route)).Should().Be(1,
                    "the loop ends by cancellation, so only a final flush in a finally can write what is still queued");
            }
            finally
            {
                // ReSharper disable once MethodSupportsCancellation
                await dbContext.WafAttack.Where(w => w.Route == route).DeleteAsync();
            }
        }

        [Fact]
        public async Task AnAttackCarryingANulCharacterIsStoredWithTheCharacterMadeVisibleAsync()
        {
            var route = $"/waf-nul-flush/{Guid.NewGuid():N}";

            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString,
                ["WafEnabled"] = "True",
                ["WafFlushInterval"] = "h",
                ["WafFlushIntervalValue"] = "1"
            });

            WafAttackCapture.Enqueue(new WafAttackCaptureEntry
            {
                CreatedDate = DateTime.UtcNow, Transport = "http", Route = route, Method = "GET",
                RemoteIp = "127.0.0.1", UserName = "test", SignatureId = 1, SignatureName = "test",
                Category = "test", MatchedField = "q", MatchedValue = "invoice.pdf\0.exe", Action = "Logged",
                CorrelationId = Guid.NewGuid().ToString()
            });

            var service = new WafAttackFlushService(environment, TestLog.NoOp,
                new Jube.BackgroundJobs.BackgroundJobRegistry());
            using var drained = new CancellationTokenSource();

            var running = service.StartAsync(drained.Token);
            await drained.CancelAsync();
            await running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            running.IsCanceled.Should().BeTrue();

            await using var dbContext = fx.GetDbContext();

            try
            {
                // ReSharper disable once MethodSupportsCancellation
                (await dbContext.WafAttack.Where(w => w.Route == route).Select(w => w.MatchedValue).ToListAsync())
                    .Should().Equal(["invoice.pdf\\0.exe"],
                        "Postgres refuses a NUL in text, and one such attack would otherwise fail the flush of every other");
            }
            finally
            {
                // ReSharper disable once MethodSupportsCancellation
                await dbContext.WafAttack.Where(w => w.Route == route).DeleteAsync();
            }
        }
    }
}