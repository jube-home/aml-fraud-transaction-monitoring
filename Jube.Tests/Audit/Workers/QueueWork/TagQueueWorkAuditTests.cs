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
using Jube.Engine.BackgroundTasks.TaskStarters.Models;
using Jube.Engine.BackgroundTasks.TaskStarters.QueueWork;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Audit.Workers.Support;
using Jube.Test.Engine.Queues;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Audit.Workers.QueueWork
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class TagQueueWorkAuditTests(DatabaseFixture fx)
    {
        private TagQueueWork Work(RespMessageQueue<TagMessage> queue) => new(
            TestDynamicEnvironment.Create(new Dictionary<string, string>
                { ["ConnectionString"] = fx.ConnectionString }),
            queue, QueueProbe.DeadLetters(fx.ConnectionString), QueueProbe.DrainedArchive(), TestLog.NoOp,
            retryInterval: TimeSpan.FromMilliseconds(50));

        private async Task<(RespMessageQueueOwner Owner, Guid Entry)> SeedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantRegistryId, modelId) = await TenantModelProbe.SeedAsync(dbContext);
            var entry = Guid.NewGuid();
            var json = new JObject { ["payload"] = new JObject { ["AccountId"] = "ZzTestWp3Tag" } }.ToString(
                Newtonsoft.Json.Formatting.None);
            await dbContext.InsertAsync(new Archive
            {
                EntityAnalysisModelInstanceEntryGuid = entry,
                EntityAnalysisModelId = modelId,
                Json = json,
                CreatedDate = DateTime.UtcNow
            });

            return (new RespMessageQueueOwner(tenantRegistryId, null), entry);
        }

        private static TagMessage Message(Guid entry, params string[] tags) => new()
        {
            EntityAnalysisModelInstanceEntryGuid = entry, Tag = tags, UserName = "ZzTestUser",
            EnqueuedDate = DateTime.UtcNow
        };

        private async Task<(string[] JsonTags, List<string> ArchiveTags)> ReadAsync(Guid entry)
        {
            await using var dbContext = fx.GetDbContext();
            var archive = await dbContext.Archive.FirstAsync(a => a.EntityAnalysisModelInstanceEntryGuid == entry);
            var tags = JObject.Parse(archive.Json)["tag"]?.Select(t => (string)t!).ToArray() ?? [];
            var rows = await dbContext.ArchiveTag.Where(t => t.EntityAnalysisModelInstanceEntryGuid == entry)
                .Select(t => t.Name).ToListAsync();

            return (tags, rows);
        }

        private async Task<List<short>> ReasonsAsync(RespMessageQueueOwner owner)
        {
            await using var dbContext = fx.GetDbContext();

            return await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId);
        }

        [RespFact]
        public async Task ATagMessageUpdatesTheArchiveJsonTheCaseJsonAndTheArchiveTagRowsAsync()
        {
            var (owner, entry) = await SeedAsync();
            await using var seed = await WorkersCaseWorkflowSeed.CreateAsync(fx);
            var workflow = await seed.AddWorkflowAsync(3);
            await WorkersCaseRun.CreateAsync(fx, seed.NewCreateCase(entry, workflow, 0, "ZzTestWp3Tag", "{}"),
                throwOnFailure: true);
            var queue = TestRespMessageQueues.Queue<TagMessage>(RespMessageQueueName.Tag, owner);
            await queue.EnqueueAsync(owner, Message(entry, "ZzTestTagA", "ZzTestTagB"), CancellationToken.None);

            await QueueProbe.RunUntilAsync(queue, 100, Work(queue).ProcessAsync,
                async () => await QueueProbe.SettledAsync(queue, owner));

            var (jsonTags, archiveTags) = await ReadAsync(entry);
            jsonTags.Should().Equal("ZzTestTagA", "ZzTestTagB");
            archiveTags.Should().BeEquivalentTo("ZzTestTagA", "ZzTestTagB");
            await using var dbContext = fx.GetDbContext();
            (await dbContext.ArchiveTag.Where(t => t.EntityAnalysisModelInstanceEntryGuid == entry)
                .Select(t => t.CreatedUser).Distinct().ToListAsync()).Should().Equal("ZzTestUser");
            var caseJson = (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3Tag")).Single().Json;
            var archiveJson = (await dbContext.Archive.FirstAsync(a => a.EntityAnalysisModelInstanceEntryGuid == entry))
                .Json;
            caseJson.Should().Be(archiveJson);
            (await ReasonsAsync(owner)).Should().BeEmpty();
        }

        [RespFact]
        public async Task ATagDeliveredTwiceLeavesEachTagOnceAndNothingDeadLetteredAsync()
        {
            var (owner, entry) = await SeedAsync();
            var queue = TestRespMessageQueues.Queue<TagMessage>(RespMessageQueueName.Tag, owner);
            var work = Work(queue);

            await WorkersAbandonedHost.RedeliverAsync(RespMessageQueueName.Tag, owner, Message(entry, "ZzTestTagA"),
                work.ProcessAsync);

            var (jsonTags, archiveTags) = await ReadAsync(entry);
            jsonTags.Should().Equal("ZzTestTagA");
            archiveTags.Should().Equal("ZzTestTagA");
            (await ReasonsAsync(owner)).Should().BeEmpty();
        }

        [RespFact]
        public async Task TwoConsumersOfOneTagMessageTagItInExactlyOneHostAsync()
        {
            var (owner, entry) = await SeedAsync();
            var queue = TestRespMessageQueues.Queue<TagMessage>(RespMessageQueueName.Tag, owner);
            var work = Work(queue);

            var batchesWithWork = await WorkersTwoConsumers.DrainOneMessageAsync(RespMessageQueueName.Tag, owner,
                Message(entry, "ZzTestTagA"), 100, work.ProcessAsync);

            batchesWithWork.Should().Be(1);
            var (jsonTags, archiveTags) = await ReadAsync(entry);
            jsonTags.Should().Equal("ZzTestTagA");
            archiveTags.Should().Equal("ZzTestTagA");
            (await ReasonsAsync(owner)).Should().BeEmpty();
        }
    }
}