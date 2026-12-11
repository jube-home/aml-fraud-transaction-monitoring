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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Engine.Observability;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Engine.Observability
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RespMessageQueueFlushTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly string instance = $"{DatabaseFixture.Prefix}Mq{Guid.NewGuid():N}";

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.RespMessageQueuePerformanceCounter.Where(w => w.Instance == instance).DeleteAsync();
        }

        [RespFact]
        public async Task ARowIsWrittenOnlyForAQueueWithDepthOrActivityAndCountsAreSinceTheLastSampleAsync()
        {
            await using var host = TestRespMessageQueueHost.Create();
            var owner = TestRespMessageQueueHost.NewOwner();
            var model = new EntityAnalysisModelQueueOwner
            {
                Id = 12345, Guid = owner.EntityAnalysisModelGuid!.Value, TenantRegistryId = owner.TenantRegistryId
            };
            var queue = new RespMessageQueue<string>(RespMessageQueueName.Notification, host.Connection,
                () => [owner]);

            await queue.EnqueueAsync(owner, "one", CancellationToken.None);
            await queue.EnqueueAsync(owner, "two", CancellationToken.None);
            await queue.EnqueueAsync(owner, "three", CancellationToken.None);
            var taken = await queue.TryDequeueAsync(owner, 1, CancellationToken.None);
            await queue.AckAsync(taken!, CancellationToken.None);
            var returned = await queue.TryDequeueAsync(owner, 1, CancellationToken.None);
            await queue.NackAsync(returned!, true, CancellationToken.None);
            host.Connection.Counters.DeadLettered(owner, RespMessageQueueName.Notification, 1);

            await using var dbContext = fx.GetDbContext();

            var first = await RespMessageQueueFlush.FlushAsync(dbContext, instance, DateTime.UtcNow, host.Connection,
                [model]);
            var second = await RespMessageQueueFlush.FlushAsync(dbContext, instance, DateTime.UtcNow,
                host.Connection, [model]);

            first.Should().Be(1);
            second.Should().Be(1, "the queue is still two deep");

            var rows = await dbContext.RespMessageQueuePerformanceCounter.Where(w => w.Instance == instance)
                .OrderBy(o => o.Id).ToListAsync();

            rows[0].TenantRegistryId.Should().Be(owner.TenantRegistryId);
            rows[0].EntityAnalysisModelId.Should().Be(12345);
            rows[0].QueueId.Should().Be((short)RespMessageQueueName.Notification);
            rows[0].Depth.Should().Be(2);
            rows[0].Enqueued.Should().Be(3);
            rows[0].Processed.Should().Be(1);
            rows[0].Requeued.Should().Be(1);
            rows[0].DeadLettered.Should().Be(1);
            (rows[1].Enqueued + rows[1].Processed + rows[1].Requeued + rows[1].DeadLettered).Should().Be(0);
        }
    }
}
