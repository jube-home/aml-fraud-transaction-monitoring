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

using System.Linq;
using System.Threading;
using Jube.Data.Poco;
using Jube.RespMessageQueue.Models;
using LinqToDB;
using LinqToDB.Async;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.BackgroundTasks.TaskStarters;
using Jube.Engine.BackgroundTasks.TaskStarters.Models;
using Jube.TaskCancellation;
using Jube.Test.Engine.Queues;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ConnectionLeak;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.ConnectionLeak
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class TaggingStarterConnectionLeakTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const int TagCount = 20;
        private readonly string isolated = PoolHeadroom.CreateIsolatedConnectionString(fx.ConnectionString, 4);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public Task DisposeAsync()
        {
            PoolHeadroom.ClearPool(isolated);

            return Task.CompletedTask;
        }

        [RespFact]
        public async Task ProcessingManyTagsOpensAContextPerTagAndNeverHoldsAPooledConnectionAsync()
        {
            var cancellation = new CancellationTokenProvider();
            var log = new TestLog(false);

            var context = new Jube.Engine.BackgroundTasks.Context.Context
            {
                Services =
                {
                    Log = log,
                    TaskCoordinator = new TaskCoordinator(cancellation, log),
                    DynamicEnvironment = ModelEngineHost.CreateEnvironment(new Dictionary<string, string>
                    {
                        ["ConnectionString"] = isolated,
                        ["ReportConnectionString"] = isolated
                    })
                }
            };

            await using var tenancy = fx.GetDbContext();
            var (tenantRegistryId, modelId) = await TenantModelProbe.SeedAsync(tenancy);
            var owner = new RespMessageQueueOwner(tenantRegistryId, null);
            context.ConcurrentQueues.PendingTagging =
                TestRespMessageQueues.Queue<TagMessage>(RespMessageQueueName.Tag, owner);
            var guids = Enumerable.Range(0, TagCount).Select(_ => Guid.NewGuid()).ToArray();

            await using (var seed = fx.GetDbContext())
            {
                foreach (var guid in guids)
                {
                    await seed.InsertAsync(new Archive
                    {
                        EntityAnalysisModelInstanceEntryGuid = guid, EntityAnalysisModelId = modelId, Json = "{}",
                        CreatedDate = DateTime.UtcNow
                    });
                }
            }

            foreach (var guid in guids)
            {
                await context.ConcurrentQueues.PendingTagging.EnqueueAsync(owner, new TagMessage
                {
                    Tag = ["leak-guard"],
                    EntityAnalysisModelInstanceEntryGuid = guid,
                    UserName = "leak-guard"
                }, CancellationToken.None);
            }

            var run = new TaggingStarter(context).StartAsync();

            var deadline = DateTime.UtcNow.AddSeconds(30);

            await using var reader = fx.GetDbContext();

            while (await reader.ArchiveTag.CountAsync(w => guids.Contains(w.EntityAnalysisModelInstanceEntryGuid))
                   < TagCount && DateTime.UtcNow < deadline)
            {
                await Task.Delay(100);
            }

            (await reader.ArchiveTag.CountAsync(w => guids.Contains(w.EntityAnalysisModelInstanceEntryGuid)))
                .Should().Be(TagCount, "the starter must drain the queue");
            (await context.ConcurrentQueues.PendingTagging.CountAsync(owner, CancellationToken.None)).Should().Be(0);

            cancellation.Cancel();

            try
            {
                await run.WaitAsync(TimeSpan.FromSeconds(30));
            }
            // codeql[cs/empty-catch-block]
            catch (OperationCanceledException)
            {
            }

            await PoolHeadroom.AssertEveryConnectionIsBackInThePoolAsync(isolated, "TaggingStarter");
        }
    }
}