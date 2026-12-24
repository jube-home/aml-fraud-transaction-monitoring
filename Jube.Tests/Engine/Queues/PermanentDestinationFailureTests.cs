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
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Case.Outbound;
using Jube.Engine.BackgroundTasks.TaskStarters.QueueWork;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.Helpers;
using Jube.Engine.Helpers.Models;
using Jube.Dto.Options;
using Jube.Engine.BackgroundTasks.TaskStarters.Models;
using Jube.RespMessageQueue.Models;
using Jube.TaskCancellation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;
using BackgroundContext = Jube.Engine.BackgroundTasks.Context.Context;

namespace Jube.Test.Engine.Queues
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PermanentDestinationFailureTests(DatabaseFixture fx) : IDisposable
    {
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

        private async Task<List<short>> ReasonsAsync(RespMessageQueueOwner owner)
        {
            await using var dbContext = fx.GetDbContext();

            return await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId);
        }

        private async Task<(Exception? Failure, List<short> Reasons)> SendWebhookAsync(int status)
        {
            using var endpoint = new SwitchableHttpEndpoint();
            endpoint.Answer(status);
            var context = NewContext(new Dictionary<string, string>
            {
                [OutboundHostPolicy.AllowedCidrsKey] = "127.0.0.0/8"
            });
            var owner = QueueProbe.NewOwner();
            var queue = TestRespMessageQueues.Queue<Webhook>(RespMessageQueueName.Webhook, owner);
            await queue.EnqueueAsync(owner,
                new Webhook { Url = endpoint.Url, HttpEndpointTypeId = 1, Body = "{}" }, CancellationToken.None);
            var work = new WebhookQueueWork(context, QueueProbe.DeadLetters(fx.ConnectionString));
            var batch = await queue.TryDequeueAsync(owner, 1, CancellationToken.None);
            Exception? failure = null;

            try
            {
                await work.ProcessAsync(batch);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                failure = ex;
            }

            await queue.AckAsync(batch, CancellationToken.None);

            return (failure, await ReasonsAsync(owner));
        }

        [RespTheory]
        [InlineData(400)]
        [InlineData(404)]
        [InlineData(410)]
        [InlineData(422)]
        public async Task AWebhookTheEndpointCanNeverAcceptIsDeadLetteredAsync(int status)
        {
            var (failure, reasons) = await SendWebhookAsync(status);

            failure.Should().BeNull();
            reasons.Should().Equal((short)RespMessageQueueDeadLetterReason.DestinationRejected);
        }

        [RespTheory]
        [InlineData(408)]
        [InlineData(429)]
        [InlineData(500)]
        [InlineData(503)]
        public async Task AWebhookThatMayYetSucceedStaysQueuedAsync(int status)
        {
            var (failure, reasons) = await SendWebhookAsync(status);

            failure.Should().NotBeNull();
            reasons.Should().BeEmpty();
        }

        [RespTheory]
        [InlineData(1, "not-an-address")]
        [InlineData(1, "")]
        [InlineData(1, null)]
        [InlineData(2, "")]
        [InlineData(2, null)]
        [InlineData(2, "to@example.com")]
        [InlineData(2, "+++")]
        public async Task ANotificationWithAnInvalidDestinationIsDeadLetteredWithoutBeingSentAsync(int type,
            string? destination)
        {
            var handler = new SwitchableHttpHandler();
            DispatchNotificationHelpers.HttpClient = new HttpClient(handler);
            var context = NewContext(new Dictionary<string, string> { ["ClickatellAPIKey"] = "key" });
            var owner = QueueProbe.NewOwner();
            var queue = TestRespMessageQueues.Queue<Notification>(RespMessageQueueName.Notification, owner);
            await queue.EnqueueAsync(owner, new Notification
            {
                NotificationTypeId = type, NotificationDestination = destination!, NotificationSubject = "s",
                NotificationBody = "b"
            }, CancellationToken.None);
            var work = new NotificationQueueWork(context, QueueProbe.DeadLetters(fx.ConnectionString));
            var batch = await queue.TryDequeueAsync(owner, 1, CancellationToken.None);

            await work.ProcessAsync(batch);
            await queue.AckAsync(batch, CancellationToken.None);

            handler.Attempts.Should().Be(0);
            (await ReasonsAsync(owner)).Should()
                .Equal((short)RespMessageQueueDeadLetterReason.DestinationRejected);
        }

        [RespFact]
        public async Task AnEmailWithNoSmtpSettingsIsDeadLetteredAndRecordsAFailedHoldLegAsync()
        {
            var context = NewContext(new Dictionary<string, string>());
            var owner = QueueProbe.NewOwner();
            var legs = TestRespMessageQueues.Queue<HoldLegMessage>(RespMessageQueueName.HoldLeg, owner);
            context.ConcurrentQueues.PendingHoldLegs = legs;
            var queue = TestRespMessageQueues.Queue<Notification>(RespMessageQueueName.Notification, owner);
            await queue.EnqueueAsync(owner, new Notification
            {
                NotificationTypeId = 1, NotificationDestination = "to@example.com", NotificationSubject = "s",
                NotificationBody = "b", EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                TenantRegistryId = owner.TenantRegistryId,
                EntityAnalysisModelGuid = owner.EntityAnalysisModelGuid!.Value
            }, CancellationToken.None);
            var work = new NotificationQueueWork(context, QueueProbe.DeadLetters(fx.ConnectionString));
            var batch = await queue.TryDequeueAsync(owner, 1, CancellationToken.None);

            await work.ProcessAsync(batch);
            await queue.AckAsync(batch, CancellationToken.None);

            (await ReasonsAsync(owner)).Should()
                .Equal((short)RespMessageQueueDeadLetterReason.DestinationRejected);
            (await TestRespMessageQueues.TakeAllAsync(legs, owner)).Should().ContainSingle()
                .Which.Leg.OutcomeId.Should().Be((int)ResponseHoldLegOutcome.Failed);
        }

        [Theory]
        [InlineData("+44 (0) 1234-567.890", true)]
        [InlineData("447700900000", true)]
        [InlineData("0800-CALL-NOW", false)]
        [InlineData("+()", false)]
        public void OnlyADestinationThatCannotBeAPhoneNumberIsInvalid(string destination, bool expected)
        {
            NotificationDestinationValidity.IsPhoneNumber(destination).Should().Be(expected);
        }
    }
}