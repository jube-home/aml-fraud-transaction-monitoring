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

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Engine.BackgroundTasks.Context;
using Jube.Engine.BackgroundTasks.TaskStarters;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.RespMessageQueue.Models;
using Jube.Test.Engine.Queues;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.BackgroundTasks
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ManageCountersQueueBalanceTests(DatabaseFixture fx)
    {
        [RespFact]
        public async Task TheBalanceRecordsTheDepthOfEachOfTheArchiveAndActivationWatcherQueuesAsync()
        {
            var owner = QueueProbe.NewOwner();
            var archive = TestRespMessageQueues.Archive(owner);
            var watcher = TestRespMessageQueues.Queue<ActivationWatcher>(RespMessageQueueName.ActivationWatcher, owner);
            await archive.EnqueueAsync(owner, new EntityAnalysisModelInstanceEntryPayload(), CancellationToken.None);
            await watcher.EnqueueAsync(owner, new ActivationWatcher(), CancellationToken.None);
            await watcher.EnqueueAsync(owner, new ActivationWatcher(), CancellationToken.None);
            var model = new EntityAnalysisModel
            {
                Instance = { Guid = owner.EntityAnalysisModelGuid!.Value, TenantRegistryId = owner.TenantRegistryId },
                ConcurrentQueues = { PersistToDatabaseAsync = archive, PersistToActivationWatcherAsync = watcher }
            };
            var context = new Context
            {
                Services =
                {
                    Log = TestLog.NoOp,
                    ImplicitAsyncInvocationTracker =
                        new Jube.Engine.EntityAnalysisModelInvoke.ImplicitAsync.ImplicitAsyncInvocationTracker(
                            TestLog.NoOp),
                    DynamicEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["ConnectionString"] = fx.ConnectionString
                    })
                }
            };

            await new ManageCountersStarter(context).UpdateQueueBalancesInDatabaseAtModelLevelAsync(model);

            await using var dbContext = fx.GetDbContext();
            var balance = await dbContext.GetTable<EntityAnalysisModelAsynchronousQueueBalance>()
                .SingleAsync(w => w.EntityAnalysisModelGuid == model.Instance.Guid);
            balance.Archive.Should().Be(1);
            balance.ActivationWatcher.Should().Be(2);
        }
    }
}
