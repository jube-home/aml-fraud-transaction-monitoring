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
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Case.Outbound;
using Jube.Data.Poco;
using Jube.Data.Helpers;
using Jube.Engine.BackgroundTasks.TaskStarters.Models;
using Jube.Engine.BackgroundTasks.TaskStarters.QueueWork;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.Helpers;
using Jube.Engine.Helpers.Models;
using Jube.RespMessageQueue.Models;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Xunit;
using ActivationWatcher = Jube.Data.Poco.ActivationWatcher;
using BackgroundContext = Jube.Engine.BackgroundTasks.Context.Context;

namespace Jube.Test.Engine.Queues
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class OtherQueueWorkTests(DatabaseFixture fx) : IDisposable
    {
        private const string Unreachable = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1;";
        private readonly HttpClient original = DispatchNotificationHelpers.HttpClient;

        public void Dispose()
        {
            DispatchNotificationHelpers.HttpClient = original;
        }

        private static BackgroundContext NewContext(Dictionary<string, string> settings)
        {
            return new BackgroundContext
            {
                Services =
                {
                    Log = TestLog.NoOp,
                    DynamicEnvironment = TestDynamicEnvironment.Create(settings),
                    TaskCoordinator = new TaskCoordinator(new CancellationTokenProvider(), TestLog.NoOp)
                }
            };
        }

        private static ActivationWatcher NewWatcher(string? key, string value)
        {
            return new ActivationWatcher
            {
                Key = key!,
                KeyValue = value,
                ActivationRuleSummary = "rule",
                ResponseElevationContent = "content",
                BackColor = "#000000",
                ForeColor = "#ffffff",
                CreatedDate = DateTime.UtcNow
            };
        }

        private async Task<int> WatcherRowsAsync(string value)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.ActivationWatcher.CountAsync(w => w.KeyValue == value);
        }

        [RespFact]
        public async Task AWebhookWaitsOutAnEndpointThatIsDownAndIsDeliveredOnceWithTheSameIdempotencyKeyAsync()
        {
            using var endpoint = new SwitchableHttpEndpoint();
            var context = NewContext(new Dictionary<string, string>
            {
                [OutboundHostPolicy.AllowedCidrsKey] = "127.0.0.0/8"
            });
            var owner = QueueProbe.NewOwner();
            var queue = TestRespMessageQueues.Queue<Webhook>(RespMessageQueueName.Webhook, owner);
            var key = Guid.NewGuid();
            await queue.EnqueueAsync(owner, new Webhook
            {
                Url = endpoint.Url, HttpEndpointTypeId = 1, Body = "{}", IdempotencyKey = key,
                TenantRegistryId = owner.TenantRegistryId
            }, CancellationToken.None);
            var work = new WebhookQueueWork(context, QueueProbe.DeadLetters(fx.ConnectionString));
            var failures = 0;

            await QueueProbe.RunUntilAsync(queue, 1, async (batch, token) =>
            {
                try
                {
                    await work.ProcessAsync(batch, token);
                }
                catch
                {
                    failures++;
                    endpoint.Recover();

                    throw;
                }
            }, async () => endpoint.Requests.Any(a => a.Status == 200) && await QueueProbe.SettledAsync(queue, owner));

            failures.Should().BeGreaterThan(0);
            endpoint.Requests.Count(c => c.Status == 200).Should().Be(1);
            endpoint.Requests.Should().OnlyContain(r => r.IdempotencyKey == key.ToString());
        }

        [RespFact]
        public async Task AWebhookRefusedByTheOutboundPolicyIsAcknowledgedAndNotRetriedAsync()
        {
            var context = NewContext(new Dictionary<string, string>());
            var owner = QueueProbe.NewOwner();
            var queue = TestRespMessageQueues.Queue<Webhook>(RespMessageQueueName.Webhook, owner);
            await queue.EnqueueAsync(owner,
                new Webhook { Url = "http://127.0.0.1:1/hook", HttpEndpointTypeId = 1, Body = "{}" },
                CancellationToken.None);
            var work = new WebhookQueueWork(context, QueueProbe.DeadLetters(fx.ConnectionString));

            var batch = await queue.TryDequeueAsync(owner, 1, CancellationToken.None);
            var act = () => work.ProcessAsync(batch);

            await act.Should().NotThrowAsync();
            await queue.AckAsync(batch, CancellationToken.None);
        }

        [RespFact]
        public async Task ATextMessageTheProviderCannotTakeIsRetriedAndThenSentOnceAsync()
        {
            var handler = new SwitchableHttpHandler();
            DispatchNotificationHelpers.HttpClient = new HttpClient(handler);
            var context = NewContext(new Dictionary<string, string> { ["ClickatellAPIKey"] = "key" });
            var owner = QueueProbe.NewOwner();
            var queue = TestRespMessageQueues.Queue<Notification>(RespMessageQueueName.Notification, owner);
            await queue.EnqueueAsync(owner, new Notification
            {
                NotificationTypeId = 2, NotificationDestination = "+441234567890", NotificationBody = "b"
            }, CancellationToken.None);
            var work = new NotificationQueueWork(context, QueueProbe.DeadLetters(fx.ConnectionString));
            var failures = 0;

            await QueueProbe.RunUntilAsync(queue, 1, async (batch, token) =>
            {
                try
                {
                    await work.ProcessAsync(batch, token);
                }
                catch
                {
                    if (++failures == 2)
                    {
                        handler.Recover();
                    }

                    throw;
                }
            }, async () => handler.Delivered > 0 && await QueueProbe.SettledAsync(queue, owner));

            failures.Should().Be(2);
            handler.Delivered.Should().Be(1);
        }

        [RespFact]
        public async Task AnEmailTheMailServerCannotTakeIsAFailureAndStaysQueuedAsync()
        {
            var context = NewContext(new Dictionary<string, string>
            {
                ["SMTPHost"] = "127.0.0.1", ["SMTPPort"] = "1", ["SMTPUser"] = "u", ["SMTPPassword"] = "p",
                ["SMTPFrom"] = "from@example.com", ["SMTPEnableSsl"] = "False"
            });
            var owner = QueueProbe.NewOwner();
            var queue = TestRespMessageQueues.Queue<Notification>(RespMessageQueueName.Notification, owner);
            await queue.EnqueueAsync(owner, new Notification
            {
                NotificationTypeId = 1, NotificationDestination = "to@example.com", NotificationSubject = "s",
                NotificationBody = "b"
            }, CancellationToken.None);
            var work = new NotificationQueueWork(context, QueueProbe.DeadLetters(fx.ConnectionString));
            var batch = await queue.TryDequeueAsync(owner, 1, CancellationToken.None);

            var act = () => work.ProcessAsync(batch);

            await act.Should().ThrowAsync<Exception>();
            await queue.NackAsync(batch, true, CancellationToken.None);
            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(1);
        }

        [RespFact]
        public async Task AProcessTheDatabaseRefusesForAWhileIsRetriedAndWrittenOnceAsync()
        {
            ProcessEventEmitter.Enable(true);
            var owner = QueueProbe.NewOwner();
            var entry = Guid.NewGuid();

            try
            {
                var context = NewContext(new Dictionary<string, string> { ["ConnectionString"] = fx.ConnectionString });
                var queue = TestRespMessageQueues.Queue<ActivationProcess>(RespMessageQueueName.Process, owner);
                await queue.EnqueueAsync(owner, new ActivationProcess
                {
                    TenantRegistryId = owner.TenantRegistryId, ProcessDefinitionKey = "review",
                    EntityAnalysisModelInstanceEntryGuid = entry
                }, CancellationToken.None);
                var work = new ProcessQueueWork(context, QueueProbe.DeadLetters(fx.ConnectionString));
                var failures = 0;
                await using var dbContext = fx.GetDbContext();
                var name = $"process_down_{Guid.NewGuid():N}";
                await dbContext.ExecuteAsync(
                    $"CREATE FUNCTION \"{name}\"() RETURNS trigger LANGUAGE plpgsql AS " +
                    "$$ BEGIN RAISE EXCEPTION 'down'; END $$; " +
                    $"CREATE TRIGGER \"{name}\" BEFORE INSERT ON \"ProcessOutbox\" FOR EACH ROW " +
                    $"WHEN (NEW.\"BusinessKey\" = '{entry}') EXECUTE FUNCTION \"{name}\"()");

                await QueueProbe.RunUntilAsync(queue, 1, async (batch, token) =>
                    {
                        try
                        {
                            await work.ProcessAsync(batch, token);
                        }
                        catch
                        {
                            failures++;
                            await using var repair = fx.GetDbContext();
                            await repair.ExecuteAsync(
                                $"DROP TRIGGER \"{name}\" ON \"ProcessOutbox\"; DROP FUNCTION \"{name}\"()", token);

                            throw;
                        }
                    },
                    async () => await dbContext.ProcessOutbox.AnyAsync(w => w.BusinessKey == entry.ToString())
                                && await QueueProbe.SettledAsync(queue, owner));

                failures.Should().Be(1);
                (await dbContext.ProcessOutbox.CountAsync(w => w.BusinessKey == entry.ToString())).Should().Be(1);
            }
            finally
            {
                ProcessEventEmitter.Enable(false);
                await using var cleanup = fx.GetDbContext();
                await cleanup.ProcessEmission.Where(w => w.BusinessKey == entry.ToString()).DeleteAsync();
                await cleanup.ProcessOutbox.Where(w => w.BusinessKey == entry.ToString()).DeleteAsync();
            }
        }

        [RespFact]
        public async Task AWatcherRowWaitsOutADatabaseThatIsDownAndIsWrittenOnceAsync()
        {
            var owner = QueueProbe.NewOwner();
            var value = Guid.NewGuid().ToString("N");
            var queue = TestRespMessageQueues.Queue<ActivationWatcher>(RespMessageQueueName.ActivationWatcher, owner);
            await queue.EnqueueAsync(owner, NewWatcher("AccountId", value), CancellationToken.None);
            var down = new ActivationWatcherQueueWork(
                TestDynamicEnvironment.Create(new Dictionary<string, string> { ["ConnectionString"] = Unreachable }),
                QueueProbe.DeadLetters(fx.ConnectionString), TestLog.NoOp);
            var up = new ActivationWatcherQueueWork(
                TestDynamicEnvironment.Create(new Dictionary<string, string>
                    { ["ConnectionString"] = fx.ConnectionString }),
                QueueProbe.DeadLetters(fx.ConnectionString), TestLog.NoOp);
            var attempts = 0;

            await QueueProbe.RunUntilAsync(queue, 100,
                (batch, token) => (++attempts == 1 ? down : up).ProcessAsync(batch, token),
                async () => await WatcherRowsAsync(value) > 0 && await QueueProbe.SettledAsync(queue, owner));

            attempts.Should().Be(2);
            (await WatcherRowsAsync(value)).Should().Be(1);
        }

        [RespFact]
        public async Task AWatcherRowTheDatabaseRejectsIsDeadLetteredAndTheRestOfTheBatchIsWrittenAsync()
        {
            var owner = QueueProbe.NewOwner();
            var value = Guid.NewGuid().ToString("N");
            var queue = TestRespMessageQueues.Queue<ActivationWatcher>(RespMessageQueueName.ActivationWatcher, owner);
            await queue.EnqueueAsync(owner, NewWatcher(null, value), CancellationToken.None);
            await queue.EnqueueAsync(owner, NewWatcher("AccountId", value), CancellationToken.None);
            var work = new ActivationWatcherQueueWork(
                TestDynamicEnvironment.Create(new Dictionary<string, string>
                    { ["ConnectionString"] = fx.ConnectionString }),
                QueueProbe.DeadLetters(fx.ConnectionString), TestLog.NoOp);
            var batch = await queue.TryDequeueAsync(owner, 100, CancellationToken.None);

            await work.ProcessAsync(batch);
            await queue.AckAsync(batch, CancellationToken.None);

            (await WatcherRowsAsync(value)).Should().Be(1);
            await using var dbContext = fx.GetDbContext();
            (await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId)).Should()
                .Equal((short)RespMessageQueueDeadLetterReason.IntegrityViolation);
        }

        [RespFact]
        public async Task ATagWaitsForItsArchiveRowAndIsThenAppliedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantRegistryId, modelId) = await TenantModelProbe.SeedAsync(dbContext);
            var owner = new RespMessageQueueOwner(tenantRegistryId, null);
            var guid = Guid.NewGuid();
            var queue = TestRespMessageQueues.Queue<TagMessage>(RespMessageQueueName.Tag, owner);
            await queue.EnqueueAsync(owner, new TagMessage
            {
                EntityAnalysisModelInstanceEntryGuid = guid, Tag = ["queued"], UserName = "queue-test"
            }, CancellationToken.None);
            var work = new TagQueueWork(
                TestDynamicEnvironment.Create(new Dictionary<string, string>
                    { ["ConnectionString"] = fx.ConnectionString }),
                queue, QueueProbe.DeadLetters(fx.ConnectionString), QueueProbe.DrainedArchive(), TestLog.NoOp,
                retryInterval: TimeSpan.FromMilliseconds(50));
            var attempts = 0;

            await QueueProbe.RunUntilAsync(queue, 100, async (batch, token) =>
                {
                    await work.ProcessAsync(batch, token);

                    if (++attempts == 2)
                    {
                        await using var seed = fx.GetDbContext();
                        await seed.InsertAsync(new Archive
                        {
                            EntityAnalysisModelInstanceEntryGuid = guid, EntityAnalysisModelId = modelId,
                            Json = "{}", CreatedDate = DateTime.UtcNow
                        }, token: token);
                    }
                },
                async () => await dbContext.ArchiveTag.AnyAsync(w => w.EntityAnalysisModelInstanceEntryGuid == guid)
                            && await QueueProbe.SettledAsync(queue, owner));

            attempts.Should().Be(3);
            (await dbContext.ArchiveTag.CountAsync(w => w.EntityAnalysisModelInstanceEntryGuid == guid)).Should()
                .Be(1);
        }
    }
}