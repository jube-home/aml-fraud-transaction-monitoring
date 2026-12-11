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
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Query.ApproveEntireModelQuery;
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Archiver;
using Jube.Engine.Helpers;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ModelScaffolding;
using LinqToDB.Data;
using Npgsql;
using Xunit;
using Xunit.Abstractions;
using Probe = Jube.Test.Engine.Archiving.ArchiveQueueProbe;

namespace Jube.Test.Engine.Outage
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class DatabaseOutageRecoveryTests(
        OutageInvokeScaffoldFixture fixture,
        ITestOutputHelper output) : IClassFixture<OutageInvokeScaffoldFixture>
    {
        private const int BeforeOutage = 3;
        private const int DuringOutage = 10;
        private const int Accepted = BeforeOutage + DuringOutage;
        private const int BatchSize = 4;
        private const string TagName = "outage-rehearsal";

        [Fact]
        public async Task ApiKeyInvocationsAcceptedWhileTheDatabaseIsUnreachableAreAllAccountedForOnceAsync()
        {
            using var webhooks = new WebhookRecordingEndpoint();
            var sms = new SmsRecordingHandler();
            var originalClient = DispatchNotificationHelpers.HttpClient;
            DispatchNotificationHelpers.HttpClient = new HttpClient(sms);

            try
            {
                await RehearseAsync(webhooks, sms);
            }
            finally
            {
                fixture.Proxy.Restore();
                DispatchNotificationHelpers.HttpClient = originalClient;
            }
        }

        private async Task RehearseAsync(WebhookRecordingEndpoint webhooks, SmsRecordingHandler sms)
        {
            var scaffold = await fixture.CreateIsolatedAsync(beforeFirstSync: s => ConfigureHoldAsync(s, webhooks.Url));
            var apiKey = await OutageApiKeys.IssueAsync(scaffold);
            await using var host = await ApiKeyInvokeHost.StartAsync(fixture.Engine, apiKey);

            await Probe.EventuallyAsync(async () => (await host.TagAsync(Guid.Empty, TagName)).Status == 200,
                "the API key has been loaded");

            var accepted = new List<(Guid Entry, string Token)>();
            await InvokeAsync(host, scaffold, BeforeOutage, accepted);

            var context = fixture.Engine.Engine.Context;
            var manager = context.Tasks.EntityAnalysisModelManager.Context;
            var owner = new RespMessageQueueOwner(scaffold.TenantRegistryId, scaffold.ModelGuid);
            var tenant = new RespMessageQueueOwner(scaffold.TenantRegistryId, null);
            var archiveQueue = manager.ConcurrentQueues.PersistToDatabaseAsync;
            Guid tagged;

            fixture.Proxy.Cut();

            try
            {
                var open = OpenApplicationConnectionAsync;
                await open.Should().ThrowAsync<NpgsqlException>();

                await Task.Delay(TimeSpan.FromSeconds(OutageInvokeScaffoldFixture.ApiKeyUserStateCacheSeconds + 2));

                await InvokeAsync(host, scaffold, DuringOutage, accepted);

                tagged = accepted[BeforeOutage].Entry;
                var tag = await host.TagAsync(tagged, TagName);
                tag.Status.Should().Be(200, tag.Body);

                (await archiveQueue.CountAsync(owner, CancellationToken.None)).Should().Be(Accepted);
                (await Probe.ArchivedAsync(accepted.Select(s => s.Entry))).Should().Be(0);
                await open.Should().ThrowAsync<NpgsqlException>();
            }
            finally
            {
                fixture.Proxy.Restore();
            }

            await InterruptAConsumerMidDrainAsync(scaffold, owner);

            await Probe.EventuallyAsync(async () =>
            {
                await context.Services.RespMessageQueueConnection.SweepAsync();

                return await archiveQueue.CountAsync(owner, CancellationToken.None) == Accepted - BatchSize;
            }, "the unacknowledged batches of the dead consumer return to the queue");

            var recreated = new ArchiverTaskStarter(manager);
            manager.Tasks.ArchiverTasks.Add(
                manager.Services.TaskCoordinator.RunAsync("ArchiverTask", _ => recreated.StartAsync()));

            var entries = accepted.Select(s => s.Entry).ToArray();

            await Probe.EventuallyAsync(async () =>
                    await Probe.ArchivedAsync(entries) >= Accepted
                    && await Probe.CasesAsync(entries) >= Accepted
                    && await TaggedAsync(tagged) >= 1
                    && Delivered(sms, accepted).Count >= Accepted
                    && Delivered(webhooks, entries).Count >= Accepted
                    && await EntriesWithBothLegsSentAsync(entries) == Accepted
                    && !await AnyPendingAsync(owner, tenant),
                "every accepted transaction is accounted for once the database has returned");

            var archived = await Probe.ArchivedAsync(entries);
            var archivedForModel = await Probe.ScalarAsync(
                "SELECT count(*) FROM \"Archive\" WHERE \"EntityAnalysisModelId\" = @value", scaffold.ModelId);
            var cases = await Probe.CasesAsync(entries);
            var tags = await TaggedAsync(tagged);
            var deadLetters = await Probe.ScalarAsync(
                "SELECT count(*) FROM \"RespMessageQueueDeadLetter\" WHERE \"TenantRegistryId\" = @value",
                scaffold.TenantRegistryId);

            output.WriteLine($"accepted {Accepted}, archive {archived}, archive for model {archivedForModel}, " +
                             $"cases {cases}, tags {tags}, sms {Delivered(sms, accepted).Count}, " +
                             $"webhooks {Delivered(webhooks, entries).Count}, dead letters {deadLetters}");

            archived.Should().Be(Accepted);
            archivedForModel.Should().Be(Accepted);
            cases.Should().Be(Accepted);
            tags.Should().Be(1);
            Delivered(sms, accepted).Should().BeEquivalentTo(accepted.Select(s => s.Token));
            Delivered(webhooks, entries).Should().BeEquivalentTo(entries);
            deadLetters.Should().Be(0);
        }

        private static List<string> Delivered(SmsRecordingHandler sms, List<(Guid Entry, string Token)> accepted)
        {
            return [.. sms.Messages.Where(accepted.Select(s => s.Token).Contains)];
        }

        private static List<Guid> Delivered(WebhookRecordingEndpoint webhooks, Guid[] entries)
        {
            return [.. webhooks.Bodies.Select(EntryOf).Where(entries.Contains)];
        }

        private async Task InterruptAConsumerMidDrainAsync(ModelScaffold scaffold, RespMessageQueueOwner owner)
        {
            var environment = fixture.Engine.Environment;
            var log = fixture.Engine.Log;
            var manager = fixture.Engine.Engine.Context.Tasks.EntityAnalysisModelManager.Context;

            using var connection = RespMessageQueueConnectionFactory.Create(fixture.Engine.CacheService,
                environment, log);
            var queue = new RespMessageQueue<EntityAnalysisModelInstanceEntryPayload>(RespMessageQueueName.Archive,
                connection, () => [owner]);

            var work = new ArchiveQueueWork(environment, new JsonSerializationHelper(),
                new RespMessageQueue<CreateCase>(RespMessageQueueName.Case, connection, () => [owner]),
                new RespMessageQueueDeadLetterWriter(environment, () => manager.EntityAnalysisModels.QueueOwners,
                    log),
                _ => fixture.Engine.FindActiveModel(scaffold.ModelGuid).Required(), log);

            var acknowledged = await queue.TryDequeueAsync(owner, BatchSize, CancellationToken.None);
            await work.ProcessAsync(acknowledged);
            await queue.AckAsync(acknowledged, CancellationToken.None);

            var committedNotAcknowledged = await queue.TryDequeueAsync(owner, BatchSize, CancellationToken.None);
            await work.ProcessAsync(committedNotAcknowledged);

            var takenNotCommitted = await queue.TryDequeueAsync(owner, BatchSize - 1, CancellationToken.None);

            acknowledged.Items.Should().HaveCount(BatchSize);
            committedNotAcknowledged.Items.Should().HaveCount(BatchSize);
            takenNotCommitted.Items.Should().HaveCount(BatchSize - 1);
        }

        private static async Task InvokeAsync(ApiKeyInvokeHost host, ModelScaffold scaffold, int count,
            List<(Guid Entry, string Token)> accepted)
        {
            for (var i = 0; i < count; i++)
            {
                var token = Guid.NewGuid().ToString("N");
                var payload = Payloads.Example()
                    .With("TxnId", token)
                    .With("AccountId", $"account-{token}")
                    .With("ChannelId", "HoldMock")
                    .With("CurrencyAmount", "100.5");

                var response = await host.InvokeAsync(scaffold.ModelGuid, payload);
                response.Status.Should().Be(200, response.Body);

                accepted.Add((EntryOf(response.Body), token));
            }
        }

        private static Guid EntryOf(string json)
        {
            using var document = JsonDocument.Parse(json);

            return document.RootElement.EnumerateObject()
                .Single(s => s.Name.Equals("entityAnalysisModelInstanceEntryGuid",
                    StringComparison.OrdinalIgnoreCase))
                .Value.GetGuid();
        }

        private async Task OpenApplicationConnectionAsync()
        {
            await using var connection = new NpgsqlConnection(
                new NpgsqlConnectionStringBuilder(fixture.ApplicationConnectionString) { Pooling = false }
                    .ConnectionString);
            await connection.OpenAsync();
        }

        private async Task<bool> AnyPendingAsync(RespMessageQueueOwner owner, RespMessageQueueOwner tenant)
        {
            var context = fixture.Engine.Engine.Context;
            var manager = context.Tasks.EntityAnalysisModelManager.Context;

            foreach (var each in new[] { owner, tenant })
            {
                if (await manager.ConcurrentQueues.PersistToDatabaseAsync.HasPendingAsync(each,
                        CancellationToken.None)
                    || await context.ConcurrentQueues.PendingTagging.HasPendingAsync(each, CancellationToken.None)
                    || await context.ConcurrentQueues.PendingHoldLegs.HasPendingAsync(each, CancellationToken.None)
                    || await manager.ConcurrentQueues.PendingCases.HasPendingAsync(each, CancellationToken.None)
                    || await manager.ConcurrentQueues.PendingNotifications.HasPendingAsync(each,
                        CancellationToken.None)
                    || await manager.ConcurrentQueues.PendingWebhooks.HasPendingAsync(each, CancellationToken.None))
                {
                    return true;
                }
            }

            return false;
        }

        private static Task<long> TaggedAsync(Guid entry)
        {
            return Probe.ScalarAsync(
                "SELECT count(*) FROM \"ArchiveTag\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @value", entry);
        }

        private static async Task<int> EntriesWithBothLegsSentAsync(Guid[] entries)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                ModelScaffold.ConnectionString, TestLog.NoOp);

            var documents = await dbContext.QueryToListAsync<string>(
                "SELECT \"Json\"::text FROM \"Archive\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@entries)",
                new DataParameter("entries", entries, LinqToDB.DataType.Undefined));

            return documents.Count(json =>
            {
                var sent = ResponseHoldJson.Read(json).Legs
                    .Where(w => w.OutcomeId == (int)ResponseHoldLegOutcome.Sent)
                    .Select(s => s.KindId)
                    .Order()
                    .ToList();

                return sent.SequenceEqual(new[] { (int)ResponseHoldLegKind.Sms, (int)ResponseHoldLegKind.Webhook }
                    .Order());
            });
        }

        private static async Task ConfigureHoldAsync(ModelScaffold scaffold, string url)
        {
            await using (var connection = new NpgsqlConnection(ModelScaffold.ConnectionString))
            {
                await connection.OpenAsync();
                await using var command = new NpgsqlCommand(
                    "UPDATE \"EntityAnalysisModelResponseElevationRange\" SET \"EnableHttpEndpoint\" = 1, " +
                    "\"HttpEndpoint\" = @url, \"HttpEndpointTypeId\" = @post, \"EnableNotification\" = 1, " +
                    "\"NotificationTypeId\" = @sms, \"NotificationDestination\" = '447700900000', " +
                    "\"NotificationSubject\" = 'Held', \"NotificationBody\" = '[@Payload.TxnId@]' " +
                    "WHERE \"EntityAnalysisModelId\" = @model AND \"Hold\" = 1", connection);
                command.Parameters.AddWithValue("url", url);
                command.Parameters.AddWithValue("post", (int)HttpEndpointType.Post);
                command.Parameters.AddWithValue("sms", (int)NotificationType.Sms);
                command.Parameters.AddWithValue("model", scaffold.ModelId);
                (await command.ExecuteNonQueryAsync()).Should().Be(1);
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                ModelScaffold.ConnectionString, TestLog.NoOp);
            await new ApproveEntireModelQuery(dbContext).ExecuteAsync(scaffold.ModelId, ModelScaffold.ApprovedBy);
        }
    }
}
