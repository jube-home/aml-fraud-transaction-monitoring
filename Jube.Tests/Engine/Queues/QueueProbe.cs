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
using Jube.Data.Context;
using Jube.Data.Repository.Models;
using Jube.Engine.BackgroundTasks.TaskStarters.QueueWork;
using Jube.Engine.Helpers;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using LinqToDB.Data;

namespace Jube.Test.Engine.Queues
{
    public static class QueueProbe
    {
        private static readonly TimeSpan patience = TimeSpan.FromSeconds(90);

        public static RespMessageQueueOwner NewOwner(bool tenantOnly = false)
        {
            return new RespMessageQueueOwner(Random.Shared.Next(1_000_000, int.MaxValue),
                tenantOnly ? null : Guid.NewGuid());
        }

        public static RespMessageQueueDeadLetterWriter DeadLetters(string connectionString)
        {
            return new RespMessageQueueDeadLetterWriter(
                TestDynamicEnvironment.Create(new Dictionary<string, string>
                {
                    ["ConnectionString"] = connectionString
                }), () => [], TestLog.NoOp);
        }

        public static TagArchiveBacklog DrainedArchive()
        {
            var archive = TestRespMessageQueues.Archive();

            return new TagArchiveBacklog(() => archive,
                () => [new EntityAnalysisModelQueueOwner { TenantRegistryId = 0, Guid = Guid.NewGuid() }]);
        }

        public static async Task RunUntilAsync<T>(RespMessageQueue<T> queue, int batchSize,
            Func<RespMessageQueueBatch<T>, CancellationToken, Task> work, Func<Task<bool>> condition)
        {
            using var stopping = new CancellationTokenSource();
            var relay = RespMessageQueueRelay.RunAsync(queue, batchSize, work, (_, _) => Task.CompletedTask, "QueueProbe", TestLog.NoOp, stopping.Token,
                initialBackoff: TimeSpan.FromMilliseconds(50), maximumBackoff: TimeSpan.FromMilliseconds(200));

            try
            {
                await UntilAsync(condition);
            }
            finally
            {
                await stopping.CancelAsync();
                await relay.WaitAsync(patience, CancellationToken.None);
            }
        }

        public static async Task UntilAsync(Func<Task<bool>> condition)
        {
            var deadline = DateTime.UtcNow + patience;

            while (!await condition())
            {
                DateTime.UtcNow.Should().BeBefore(deadline, "the condition should have become true");
                await Task.Delay(50);
            }
        }

        public static async Task<bool> SettledAsync<T>(RespMessageQueue<T> queue, RespMessageQueueOwner owner)
        {
            var marker = owner.EntityAnalysisModelGuid is { } model
                ? $"{{{owner.TenantRegistryId}:{model:N}}}"
                : $"{{{owner.TenantRegistryId}}}";
            var processing = await TestRespMessageQueues.Database.SetMembersAsync("Mq:Processing");

            return await queue.CountAsync(owner, CancellationToken.None) == 0
                   && !processing.Any(a => a.ToString().Contains(marker));
        }

        public static async Task<List<short>> DeadLetterReasonsAsync(DbContext dbContext, int tenantRegistryId)
        {
            return [.. await dbContext.QueryToListAsync<short>(
                    "SELECT \"ReasonId\" FROM \"RespMessageQueueDeadLetter\" WHERE \"TenantRegistryId\" = @tenant",
                    new DataParameter("tenant", tenantRegistryId))];
        }
    }
}
