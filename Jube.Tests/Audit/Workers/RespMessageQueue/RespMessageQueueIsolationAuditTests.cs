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
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Workers.RespMessageQueue
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RespMessageQueueIsolationAuditTests
    {
        [RespFact]
        public async Task OwnersOfDifferentTenantsAndModelsOnlyEverSeeTheirOwnMessagesAsync()
        {
            var model = Guid.NewGuid();
            var tenantA = new RespMessageQueueOwner(9000001, model);
            var tenantB = new RespMessageQueueOwner(9000002, model);
            var otherModel = new RespMessageQueueOwner(9000001, Guid.NewGuid());
            var queue = TestRespMessageQueues.Queue<string>(RespMessageQueueName.Case, tenantA, tenantB, otherModel);
            await queue.EnqueueAsync(tenantA, "a", CancellationToken.None);
            await queue.EnqueueAsync(tenantB, "b", CancellationToken.None);
            await queue.EnqueueAsync(otherModel, "c", CancellationToken.None);

            (await queue.CountAsync(tenantA, CancellationToken.None)).Should().Be(1);
            (await queue.CountAsync(tenantB, CancellationToken.None)).Should().Be(1);
            (await queue.CountAsync(otherModel, CancellationToken.None)).Should().Be(1);
            (await TestRespMessageQueues.TakeAllAsync(queue, tenantA)).Should().Equal("a");
            (await TestRespMessageQueues.TakeAllAsync(queue, tenantB)).Should().Equal("b");
            (await TestRespMessageQueues.TakeAllAsync(queue, otherModel)).Should().Equal("c");
            (await queue.CountAsync(tenantA, CancellationToken.None)).Should().Be(0);
            (await queue.CountAsync(tenantB, CancellationToken.None)).Should().Be(0);
            (await queue.CountAsync(otherModel, CancellationToken.None)).Should().Be(0);
        }
    }
}
