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
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Dto.Hold;
using Jube.Dto.Options;
using Jube.Engine.BackgroundTasks.TaskStarters.Models;
using Jube.Engine.BackgroundTasks.TaskStarters.QueueWork;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.Helpers;
using Jube.Engine.Helpers.Models;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using BackgroundContext = Jube.Engine.BackgroundTasks.Context.Context;

namespace Jube.Test.Engine.Queues
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class HoldLegQueueWorkTests(DatabaseFixture fx)
    {
        private const string Unreachable = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1;";

        private static BackgroundContext NewContext(RespMessageQueue<HoldLegMessage> queue)
        {
            return new BackgroundContext
            {
                Services =
                {
                    Log = TestLog.NoOp,
                    DynamicEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["ConnectionString"] = Unreachable
                    }),
                    TaskCoordinator = new TaskCoordinator(new CancellationTokenProvider(), TestLog.NoOp)
                },
                ConcurrentQueues = { PendingHoldLegs = queue }
            };
        }

        private static HoldLegQueueWork Work(RespMessageQueue<HoldLegMessage> queue, string connectionString,
            TimeSpan? deadLetterAfter = null)
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = connectionString
            });

            return new HoldLegQueueWork(environment, queue, QueueProbe.DeadLetters(connectionString),
                QueueProbe.DrainedArchive(), TestLog.NoOp, deadLetterAfter, TimeSpan.FromMilliseconds(50));
        }

        private static HoldLegMessage NewMessage(Guid entry)
        {
            return new HoldLegMessage
            {
                EntityAnalysisModelInstanceEntryGuid = entry,
                Leg = new ResponseHoldLeg
                {
                    KindId = (int)ResponseHoldLegKind.Webhook, OutcomeId = (int)ResponseHoldLegOutcome.Sent,
                    Date = DateTime.UtcNow, HttpStatus = 200
                },
                EnqueuedDate = DateTime.UtcNow
            };
        }

        private async Task InsertHeldArchiveAsync(Guid entry)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertAsync(new Archive
            {
                EntityAnalysisModelInstanceEntryGuid = entry, CreatedDate = DateTime.UtcNow, Version = 1,
                Json = ResponseHoldJson.Write("{}", new ResponseHold { StateId = (int)ResponseHoldState.Held })
            });
        }

        private async Task<List<ResponseHoldLeg>> LegsAsync(Guid entry)
        {
            await using var dbContext = fx.GetDbContext();

            var json = await dbContext.Archive.Where(w => w.EntityAnalysisModelInstanceEntryGuid == entry)
                .Select(s => s.Json).FirstOrDefaultAsync();

            return json == null ? [] : ResponseHoldJson.Read(json).Legs;
        }

        [RespFact]
        public async Task AWebHookOutcomeOfAHeldPaymentIsRecordedOnceAfterADatabaseOutageAsync()
        {
            var owner = QueueProbe.NewOwner();
            var entry = Guid.NewGuid();
            await InsertHeldArchiveAsync(entry);
            var queue = TestRespMessageQueues.Queue<HoldLegMessage>(RespMessageQueueName.HoldLeg, owner);

            await DispatchWebhookHelpers.DispatchWebhookAsync(NewContext(queue), new Webhook
            {
                Url = "http://127.0.0.1:1/hook", HttpEndpointTypeId = 1,
                TenantRegistryId = owner.TenantRegistryId,
                EntityAnalysisModelGuid = owner.EntityAnalysisModelGuid!.Value,
                EntityAnalysisModelInstanceEntryGuid = entry
            });

            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(1);
            var down = Work(queue, Unreachable);
            var up = Work(queue, fx.ConnectionString);
            var failures = 0;

            await QueueProbe.RunUntilAsync(queue, 100, async (batch, token) =>
            {
                if (failures >= 3)
                {
                    await up.ProcessAsync(batch, token);

                    return;
                }

                try
                {
                    await down.ProcessAsync(batch, token);
                }
                catch
                {
                    failures++;

                    throw;
                }
            }, async () => (await LegsAsync(entry)).Count > 0 && await QueueProbe.SettledAsync(queue, owner));

            failures.Should().Be(3);
            var leg = (await LegsAsync(entry)).Should().ContainSingle().Which;
            leg.OutcomeId.Should().Be((int)ResponseHoldLegOutcome.Refused);
            await using var dbContext = fx.GetDbContext();
            (await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId)).Should().BeEmpty();
        }

        [RespFact]
        public async Task ARejectedDestinationOfAHeldPaymentQueuesItsLegForTheModelOfTheMessageAsync()
        {
            var owner = QueueProbe.NewOwner();
            var entry = Guid.NewGuid();
            var queue = TestRespMessageQueues.Queue<HoldLegMessage>(RespMessageQueueName.HoldLeg, owner);

            await DispatchNotificationHelpers.RecordRejectedAsync(NewContext(queue), new Notification
            {
                NotificationTypeId = 1, TenantRegistryId = owner.TenantRegistryId,
                EntityAnalysisModelGuid = owner.EntityAnalysisModelGuid!.Value,
                EntityAnalysisModelInstanceEntryGuid = entry
            });

            var message = (await TestRespMessageQueues.TakeAllAsync(queue, owner)).Should().ContainSingle().Which;
            message.EntityAnalysisModelInstanceEntryGuid.Should().Be(entry);
            message.Leg.KindId.Should().Be((int)ResponseHoldLegKind.Email);
            message.Leg.OutcomeId.Should().Be((int)ResponseHoldLegOutcome.Failed);
        }

        [RespFact]
        public async Task ALegDeliveredTwiceIsRecordedOnceAndVersionsTheArchiveOnceAsync()
        {
            var owner = QueueProbe.NewOwner();
            var entry = Guid.NewGuid();
            await InsertHeldArchiveAsync(entry);
            var queue = TestRespMessageQueues.Queue<HoldLegMessage>(RespMessageQueueName.HoldLeg, owner);
            await queue.EnqueueAsync(owner, NewMessage(entry), CancellationToken.None);
            var work = Work(queue, fx.ConnectionString);
            var batch = await queue.TryDequeueAsync(owner, 1, CancellationToken.None);

            await work.ProcessAsync(batch);
            await work.ProcessAsync(batch);
            await queue.AckAsync(batch, CancellationToken.None);

            (await LegsAsync(entry)).Should().ContainSingle();
            await using var dbContext = fx.GetDbContext();
            (await dbContext.Archive.Where(w => w.EntityAnalysisModelInstanceEntryGuid == entry)
                .Select(s => s.Version).FirstAsync()).Should().Be(2);
            (await dbContext.ArchiveVersion.CountAsync(w => w.EntityAnalysisModelInstanceEntryGuid == entry))
                .Should().Be(1);
        }

        [RespFact]
        public async Task ALegWaitsForItsArchiveRowAsync()
        {
            var owner = QueueProbe.NewOwner();
            var entry = Guid.NewGuid();
            var queue = TestRespMessageQueues.Queue<HoldLegMessage>(RespMessageQueueName.HoldLeg, owner);
            await queue.EnqueueAsync(owner, NewMessage(entry), CancellationToken.None);
            var work = Work(queue, fx.ConnectionString);
            var attempts = 0;

            await QueueProbe.RunUntilAsync(queue, 100, async (batch, token) =>
            {
                await work.ProcessAsync(batch, token);

                if (++attempts == 2)
                {
                    await InsertHeldArchiveAsync(entry);
                }
            }, async () => (await LegsAsync(entry)).Count > 0 && await QueueProbe.SettledAsync(queue, owner));

            attempts.Should().BeGreaterThan(2);
            (await LegsAsync(entry)).Should().ContainSingle();
        }

        [RespFact]
        public async Task ALegStillWithoutAnArchiveRowAfterTheWindowIsDeadLetteredAsync()
        {
            var owner = QueueProbe.NewOwner();
            var queue = TestRespMessageQueues.Queue<HoldLegMessage>(RespMessageQueueName.HoldLeg, owner);
            await queue.EnqueueAsync(owner, NewMessage(Guid.NewGuid()), CancellationToken.None);
            await using var dbContext = fx.GetDbContext();

            await QueueProbe.RunUntilAsync(queue, 100,
                Work(queue, fx.ConnectionString, TimeSpan.FromMilliseconds(500)).ProcessAsync,
                async () => (await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId)).Count > 0
                            && await QueueProbe.SettledAsync(queue, owner));

            (await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId)).Should()
                .Equal((short)RespMessageQueueDeadLetterReason.ArchiveRowNotFound);
        }
    }
}
