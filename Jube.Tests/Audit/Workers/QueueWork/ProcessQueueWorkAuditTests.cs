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
using Jube.Test.Audit.Workers.Support;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Helpers;
using Jube.Engine.BackgroundTasks.TaskStarters.QueueWork;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.RespMessageQueue.Models;
using Jube.TaskCancellation;
using Jube.Test.Engine.Queues;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using BackgroundContext = Jube.Engine.BackgroundTasks.Context.Context;

namespace Jube.Test.Audit.Workers.QueueWork
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessQueueWorkAuditTests(DatabaseFixture fx)
    {
        [RespFact]
        public async Task AProcessMessageRedeliveredAfterTheHostDiedIsWrittenOnceAndNeverDeadLetteredAsync()
        {
            ProcessEventEmitter.Enable(true);
            var owner = QueueProbe.NewOwner();
            var entry = Guid.NewGuid();
            var context = new BackgroundContext
            {
                Services =
                {
                    Log = TestLog.NoOp,
                    DynamicEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["ConnectionString"] = fx.ConnectionString
                    }),
                    TaskCoordinator = new TaskCoordinator(new CancellationTokenProvider(), TestLog.NoOp)
                }
            };

            try
            {
                var work = new ProcessQueueWork(context, QueueProbe.DeadLetters(fx.ConnectionString));

                await WorkersAbandonedHost.RedeliverAsync(RespMessageQueueName.Process, owner,
                    new ActivationProcess
                    {
                        TenantRegistryId = owner.TenantRegistryId, ProcessDefinitionKey = "review",
                        EntityAnalysisModelInstanceEntryGuid = entry
                    }, work.ProcessAsync);

                await using var dbContext = fx.GetDbContext();
                (await dbContext.ProcessOutbox.CountAsync(w => w.BusinessKey == entry.ToString())).Should().Be(1);
                (await dbContext.ProcessEmission.CountAsync(w => w.BusinessKey == entry.ToString())).Should().Be(1);
                (await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId)).Should().BeEmpty();
            }
            finally
            {
                ProcessEventEmitter.Enable(false);
                await using var cleanup = fx.GetDbContext();
                await cleanup.ProcessEmission.Where(w => w.BusinessKey == entry.ToString()).DeleteAsync();
                await cleanup.ProcessOutbox.Where(w => w.BusinessKey == entry.ToString()).DeleteAsync();
            }
        }
    }
}
