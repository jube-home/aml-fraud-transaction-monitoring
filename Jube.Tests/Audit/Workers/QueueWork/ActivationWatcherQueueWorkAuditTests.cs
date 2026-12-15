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
using Jube.Data.Poco;
using Jube.Engine.BackgroundTasks.TaskStarters.QueueWork;
using Jube.RespMessageQueue.Models;
using Jube.Test.Audit.Workers.Support;
using Jube.Test.Engine.Queues;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Audit.Workers.QueueWork
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ActivationWatcherQueueWorkAuditTests(DatabaseFixture fx) : IAsyncLifetime
    {
        public Task InitializeAsync()
        {
            return CleanAsync();
        }

        public Task DisposeAsync()
        {
            return CleanAsync();
        }

        private async Task CleanAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.ExecuteAsync("DELETE FROM \"ActivationWatcher\" WHERE \"KeyValue\" LIKE 'ZzTestWp3Aw%'");
        }

        private ActivationWatcherQueueWork Work() => new(
            TestDynamicEnvironment.Create(new Dictionary<string, string>
                { ["ConnectionString"] = fx.ConnectionString }),
            QueueProbe.DeadLetters(fx.ConnectionString), TestLog.NoOp);

        private async Task<RespMessageQueueOwner> OwnerAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantRegistryId, _) = await TenantModelProbe.SeedAsync(dbContext);

            return new RespMessageQueueOwner(tenantRegistryId, null);
        }

        private static ActivationWatcher Message(int tenantRegistryId, string keyValue) => new()
        {
            TenantRegistryId = tenantRegistryId,
            Key = "AccountId",
            KeyValue = keyValue,
            Longitude = 1.5,
            Latitude = 2.5,
            ActivationRuleSummary = "ZzTestRule",
            ResponseElevation = 4,
            ResponseElevationContent = "c",
            BackColor = "#fff",
            ForeColor = "#000",
            CreatedDate = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc)
        };

        private async Task<List<ActivationWatcher>> RowsAsync(string keyValue)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.ActivationWatcher.Where(w => w.KeyValue == keyValue).ToListAsync();
        }

        private async Task<List<short>> ReasonsAsync(RespMessageQueueOwner owner)
        {
            await using var dbContext = fx.GetDbContext();

            return await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId);
        }

        [RespFact]
        public async Task AQueuedWatcherMessageIsInsertedAsOneRowWithEveryColumnAndNothingIsDeadLetteredAsync()
        {
            var owner = await OwnerAsync();
            var queue = TestRespMessageQueues.Queue<ActivationWatcher>(RespMessageQueueName.ActivationWatcher, owner);
            await queue.EnqueueAsync(owner, Message(owner.TenantRegistryId, "ZzTestWp3Aw1"), CancellationToken.None);

            await QueueProbe.RunUntilAsync(queue, 100, Work().ProcessAsync,
                async () => await QueueProbe.SettledAsync(queue, owner) && (await RowsAsync("ZzTestWp3Aw1")).Count > 0);

            var row = (await RowsAsync("ZzTestWp3Aw1")).Should().ContainSingle().Subject;
            row.TenantRegistryId.Should().Be(owner.TenantRegistryId);
            row.Key.Should().Be("AccountId");
            row.Longitude.Should().Be(1.5);
            row.Latitude.Should().Be(2.5);
            row.ActivationRuleSummary.Should().Be("ZzTestRule");
            row.ResponseElevation.Should().Be(4);
            row.ResponseElevationContent.Should().Be("c");
            row.BackColor.Should().Be("#fff");
            row.ForeColor.Should().Be("#000");
            row.CreatedDate.Should().Be(new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc));
            (await ReasonsAsync(owner)).Should().BeEmpty();
        }

        [RespFact]
        public async Task ABatchRetriedAfterATransientFailureMidBatchInsertsEachRowExactlyOnceAsync()
        {
            var owner = await OwnerAsync();
            var queue = TestRespMessageQueues.Queue<ActivationWatcher>(RespMessageQueueName.ActivationWatcher, owner);

            foreach (var index in Enumerable.Range(1, 5))
            {
                await queue.EnqueueAsync(owner, Message(owner.TenantRegistryId, $"ZzTestWp3Aw2-{index}"),
                    CancellationToken.None);
            }

            var name = $"wp3_aw_transient_{Guid.NewGuid():N}";
            await using var dbContext = fx.GetDbContext();
            await dbContext.ExecuteAsync(
                $"CREATE SEQUENCE \"{name}\"; " +
                $"CREATE FUNCTION \"{name}\"() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN " +
                $"IF NEW.\"KeyValue\" = 'ZzTestWp3Aw2-3' AND nextval('\"{name}\"') = 1 THEN " +
                "RAISE EXCEPTION 'transient' USING ERRCODE = '57014'; END IF; RETURN NEW; END $$; " +
                $"CREATE TRIGGER \"{name}\" BEFORE INSERT ON \"ActivationWatcher\" FOR EACH ROW EXECUTE FUNCTION \"{name}\"()");

            try
            {
                await QueueProbe.RunUntilAsync(queue, 100, Work().ProcessAsync,
                    async () => await QueueProbe.SettledAsync(queue, owner));
            }
            finally
            {
                await dbContext.ExecuteAsync(
                    $"DROP TRIGGER \"{name}\" ON \"ActivationWatcher\"; DROP FUNCTION \"{name}\"(); DROP SEQUENCE \"{name}\"");
            }

            var keyValues = new List<string>();

            foreach (var index in Enumerable.Range(1, 5))
            {
                keyValues.AddRange((await RowsAsync($"ZzTestWp3Aw2-{index}")).Select(r => r.KeyValue));
            }

            keyValues.Should().HaveCount(5);
            (await ReasonsAsync(owner)).Should().BeEmpty();
        }

        [RespFact]
        public async Task TwoConsumersOfOneMessageInsertItInExactlyOneHostAsync()
        {
            var owner = await OwnerAsync();
            var work = Work();

            var batchesWithWork = await WorkersTwoConsumers.DrainOneMessageAsync(RespMessageQueueName.ActivationWatcher,
                owner, Message(owner.TenantRegistryId, "ZzTestWp3Aw3"), 100, work.ProcessAsync);

            batchesWithWork.Should().Be(1);
            (await RowsAsync("ZzTestWp3Aw3")).Should().ContainSingle();
            (await ReasonsAsync(owner)).Should().BeEmpty();
        }

        [RespFact]
        public async Task AMessageProcessedByAHostThatDiesBeforeAcknowledgingIsInsertedOnceAfterRedeliveryAsync()
        {
            var owner = await OwnerAsync();
            var work = Work();

            await WorkersAbandonedHost.RedeliverAsync(RespMessageQueueName.ActivationWatcher, owner,
                Message(owner.TenantRegistryId, "ZzTestWp3Aw4"), work.ProcessAsync);

            (await RowsAsync("ZzTestWp3Aw4")).Should().ContainSingle();
            (await ReasonsAsync(owner)).Should().BeEmpty();
        }
    }
}