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
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Test.Engine.Queues;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Audit.Workers.Counters
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ManageCountersFlushAuditTests(DatabaseFixture fx)
    {
        private async Task<EntityAnalysisModelProcessingCounter> FlushAsync(
            Action<Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Counters> set,
            Action<Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel> after)
        {
            await using var scaffold = await ModelScaffold.CreateAsync();
            await using var host = await ModelEngineHost.StartAsync();
            await ModelSync.SyncAsync(host, scaffold);
            var model = host.FindActiveModel(scaffold.ModelGuid)!;
            var before = DateTime.UtcNow;

            model.Counters.LastModelInvokeCountersWritten = DateTime.UtcNow.AddHours(1);
            set(model.Counters);
            model.Counters.LastModelInvokeCountersWritten = DateTime.MinValue;
            model.Counters.LastCountersChecked = DateTime.MinValue;

            EntityAnalysisModelProcessingCounter? row = null;
            await QueueProbe.UntilAsync(async () =>
            {
                await using var dbContext = fx.GetDbContext();
                row = await dbContext.GetTable<EntityAnalysisModelProcessingCounter>()
                    // ReSharper disable once AccessToDisposedClosure
                    .Where(c => c.EntityAnalysisModelGuid == scaffold.ModelGuid && c.CreatedDate > before)
                    .OrderBy(c => c.Id).FirstOrDefaultAsync();

                return row != null;
            });
            after(model);

            return row!;
        }

        [RespFact]
        public async Task TheCountersOfTheMinuteAreWrittenAsOneRowForThisHostAsync()
        {
            var row = await FlushAsync(c =>
            {
                c.ModelInvokeCounter = 7;
                c.ModelInvokeGatewayCounter = 5;
                c.ModelResponseElevationCounter = 3;
                c.ResponseElevationValueLimitCounter = 2;
                c.ResponseElevationFrequencyLimitCounter = 1;
                c.ModelResponseElevationSum = 12.5;
                c.ResponseElevationValueGatewayLimitCounter = 4;
                c.ModelTotalResponseTime = 7000;
                c.MinModelResponseTime = 100;
                c.MaxModelResponseTime = 4000;
                c.ActivationWatcherCount = 6;
            }, _ => { });

            row.ModelInvoke.Should().Be(7);
            row.GatewayMatch.Should().Be(5);
            row.ResponseElevation.Should().Be(3);
            row.ResponseElevationValueLimit.Should().Be(2);
            row.ResponseElevationLimit.Should().Be(1);
            row.ResponseElevationSum.Should().Be(12.5);
            row.ResponseElevationValueGatewayLimit.Should().Be(4);
            row.ModelTotalResponseTime.Should().Be(7000);
            row.MinResponseTimeMicroseconds.Should().Be(100);
            row.MaxResponseTimeMicroseconds.Should().Be(4000);
            row.ActivationWatcher.Should().Be(6);
            row.Instance.Should().Be(Dns.GetHostName());
        }

        [RespFact]
        public async Task AfterTheFlushTheLiveCountersAreResetAndTheExtremesRestoredAsync()
        {
            var invoke = -1;
            var min = 0L;
            var max = 0L;
            var gateway = -1;
            var total = -1L;
            var sum = -1d;
            var gatewayLimit = -1;
            var written = DateTime.MinValue;
            var started = DateTime.UtcNow;

            await FlushAsync(c =>
            {
                c.ModelInvokeCounter = 7;
                c.ModelInvokeGatewayCounter = 5;
                c.ModelTotalResponseTime = 7000;
                c.MinModelResponseTime = 100;
                c.MaxModelResponseTime = 4000;
                c.ModelResponseElevationSum = 12.5;
                c.ResponseElevationValueGatewayLimitCounter = 4;
            }, model =>
            {
                invoke = model.Counters.ModelInvokeCounter;
                gateway = model.Counters.ModelInvokeGatewayCounter;
                total = model.Counters.ModelTotalResponseTime;
                sum = model.Counters.ModelResponseElevationSum;
                gatewayLimit = model.Counters.ResponseElevationValueGatewayLimitCounter;
                min = model.Counters.MinModelResponseTime;
                max = model.Counters.MaxModelResponseTime;
                written = model.Counters.LastModelInvokeCountersWritten;
            });

            invoke.Should().Be(0);
            gateway.Should().Be(0);
            total.Should().Be(0);
            sum.Should().Be(0);
            gatewayLimit.Should().Be(0);
            min.Should().Be(long.MaxValue);
            max.Should().Be(long.MinValue);
            written.Should().BeAfter(started);
        }

        [RespFact]
        public async Task IncrementsMadeWhileTheFlushIsWritingAreNotLostAsync()
        {
            await using var scaffold = await ModelScaffold.CreateAsync();
            await using var host = await ModelEngineHost.StartAsync();
            await ModelSync.SyncAsync(host, scaffold);
            var model = host.FindActiveModel(scaffold.ModelGuid)!;
            var before = DateTime.UtcNow;
            var tally = 0L;
            var stop = false;

            var incrementer = Task.Run(() =>
            {
                while (!Volatile.Read(ref stop))
                {
                    Interlocked.Increment(ref model.Counters.ModelInvokeCounter);
                    tally++;
                }
            });

            model.Counters.LastModelInvokeCountersWritten = DateTime.MinValue;
            model.Counters.LastCountersChecked = DateTime.MinValue;

            try
            {
                await QueueProbe.UntilAsync(async () =>
                {
                    await using var dbContext = fx.GetDbContext();
                    var written = await dbContext.GetTable<EntityAnalysisModelProcessingCounter>()
                        // ReSharper disable once AccessToDisposedClosure
                        .AnyAsync(c => c.EntityAnalysisModelGuid == scaffold.ModelGuid && c.CreatedDate > before);

                    return written && model.Counters.LastModelInvokeCountersWritten > before;
                });
            }
            finally
            {
                Volatile.Write(ref stop, true);
                await incrementer;
            }

            await using var readContext = fx.GetDbContext();
            var rows = await readContext.GetTable<EntityAnalysisModelProcessingCounter>()
                .Where(c => c.EntityAnalysisModelGuid == scaffold.ModelGuid && c.CreatedDate > before)
                .ToListAsync();

            var accounted = rows.Sum(r => (long)(r.ModelInvoke ?? 0)) + model.Counters.ModelInvokeCounter;

            accounted.Should().Be(tally);
        }

        [RespFact]
        public async Task AMinuteWithNoInvocationStillWritesARowWithNullExtremesAsync()
        {
            var row = await FlushAsync(_ => { }, _ => { });

            row.ModelInvoke.Should().Be(0);
            row.MinResponseTimeMicroseconds.Should().BeNull();
            row.MaxResponseTimeMicroseconds.Should().BeNull();
        }
    }
}