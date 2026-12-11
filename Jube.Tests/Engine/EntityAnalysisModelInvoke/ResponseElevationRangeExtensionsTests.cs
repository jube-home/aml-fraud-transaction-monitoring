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
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.RespMessageQueue.Models;
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Engine.InlineScriptEvents;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class ResponseElevationRangeExtensionsTests
    {
        private static Task<List<Notification>> NotificationsAsync(Context context)
        {
            return TestRespMessageQueues.TakeAllAsync(
                context.EntityAnalysisModel.ConcurrentQueues.PendingNotifications, context.QueueOwner());
        }

        private static Task<List<Webhook>> WebhooksAsync(Context context)
        {
            return TestRespMessageQueues.TakeAllAsync(context.EntityAnalysisModel.ConcurrentQueues.PendingWebhooks,
                context.QueueOwner());
        }

        private static Context NewContext(int? reprocessingRuleInstanceId)
        {
            var model = new EntityAnalysisModel { Instance = { TenantRegistryId = 7, Guid = Guid.NewGuid() } };
            model.ConcurrentQueues.PendingNotifications = TestRespMessageQueues.Queue<Notification>(
                RespMessageQueueName.Notification, new RespMessageQueueOwner(7, model.Instance.Guid));
            model.ConcurrentQueues.PendingWebhooks = TestRespMessageQueues.Queue<Webhook>(
                RespMessageQueueName.Webhook, new RespMessageQueueOwner(7, model.Instance.Guid));
            var snapshot = new ModelSnapshotBuilder(model.Snapshot).Build();

            snapshot.EntityAnalysisModelResponseElevationRanges.Add(new EntityAnalysisModelResponseElevationRange
            {
                Id = 1,
                Guid = Guid.NewGuid(),
                Name = "Review hold",
                Minimum = 1,
                Maximum = 100,
                Hold = true,
                Decline = true,
                EnableHttpEndpoint = true,
                HttpEndpoint = "http://127.0.0.1/hook",
                HttpEndpointTypeId = 1,
                EnableNotification = true,
                NotificationTypeId = 1,
                NotificationDestination = "someone@example.com",
                NotificationSubject = "Held",
                NotificationBody = "Held"
            });

            return new Context
            {
                EntityAnalysisModel = model,
                Snapshot = snapshot,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = new DictionaryNoBoxing<string>(),
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                    ReferenceDate = new DateTime(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc),
                    EntityAnalysisModelReprocessingRuleInstanceId = reprocessingRuleInstanceId,
                    ResponseElevation = new ResponseElevation { Value = 50 },
                    InvokeTaskPerformance = new InvokeTaskPerformance()
                },
                Environment = TestDynamicEnvironment.Create(),
                Stopwatch = Stopwatch.StartNew(),
                Log = TestLog.NoOp
            };
        }

        [RespFact]
        public async Task AReplayNamesTheElevationButStampsNoHoldAndDispatchesNothingAsync()
        {
            var context = NewContext(4);

            await context.ApplyResponseElevationRangeAsync();

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            payload.ResponseElevation.Name.Should().Be("Review hold");
            payload.Hold.Should().BeNull();
            (await NotificationsAsync(context)).Should().BeEmpty();
            (await WebhooksAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task AnEventMethodCanVetoTheActionsOfAResponseElevationRangeAsync()
        {
            var context = NewContext(null);

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Quiet", """
                    [ResponseElevationRangeEvent(Name = "Review hold")]
                    public Task<bool> Run(Context context, InlineScriptEvent e) { e.Cancel = true; return Task.FromResult(true); }
                """));

            await context.ApplyResponseElevationRangeAsync();

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            payload.ResponseElevation.Name.Should().Be("Review hold");
            payload.Hold.Should().BeNull();
            (await NotificationsAsync(context)).Should().BeEmpty();
            (await WebhooksAsync(context)).Should().BeEmpty();
        }

        [RespFact]
        public async Task AnEventMethodCanVetoAHoldWhileItsNotificationIsStillSentAsync()
        {
            var context = NewContext(null);

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Release", """
                    [HoldEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<Jube.Dto.Hold.ResponseHold> e) { e.Cancel = e.Value.Elevation == 50; return Task.FromResult(true); }
                """));

            await context.ApplyResponseElevationRangeAsync();

            context.EntityAnalysisModelInstanceEntryPayload.Hold.Should().BeNull();

            (await NotificationsAsync(context)).Should().ContainSingle()
                .Which.EntityAnalysisModelInstanceEntryGuid.Should().BeNull();
        }

        [RespFact]
        public async Task AnEventMethodCanRerouteANotificationAsync()
        {
            var context = NewContext(null);

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Reroute", """
                    [NotificationEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<Notification> e)
                    {
                        e.Value = new Notification
                        {
                            NotificationSubject = e.Value.NotificationSubject,
                            NotificationBody = e.Value.NotificationBody,
                            NotificationDestination = "manager@example.com",
                            NotificationTypeId = e.Value.NotificationTypeId,
                            EntityAnalysisModelInstanceEntryGuid = e.Value.EntityAnalysisModelInstanceEntryGuid
                        };

                        return Task.FromResult(true);
                    }
                """));

            await context.ApplyResponseElevationRangeAsync();

            (await NotificationsAsync(context)).Should().ContainSingle()
                .Which.NotificationDestination.Should().Be("manager@example.com");

            context.EntityAnalysisModelInstanceEntryPayload.Hold.Legs.Should()
                .Contain(leg => leg.Destination == "manager@example.com");
        }

        [RespFact]
        public async Task AnEventMethodCanVetoANotificationAsync()
        {
            var context = NewContext(null);

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Silence", """
                    [NotificationEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<Notification> e) { e.Cancel = true; return Task.FromResult(true); }
                """));

            await context.ApplyResponseElevationRangeAsync();

            (await NotificationsAsync(context)).Should().BeEmpty();
            context.EntityAnalysisModelInstanceEntryPayload.Hold.Should().NotBeNull();
        }

        [RespTheory]
        [InlineData(true, true, 2)]
        [InlineData(false, true, 2)]
        [InlineData(true, false, 1)]
        [InlineData(false, false, 0)]
        public async Task TheOutcomeIsExclusiveAndARangeWithBothFlagsIsADeclineAsync(bool hold, bool decline,
            int outcome)
        {
            var context = NewContext(null);
            var range = context.Snapshot.EntityAnalysisModelResponseElevationRanges[0];
            range.Hold = hold;
            range.Decline = decline;

            await context.ApplyResponseElevationRangeAsync();

            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevationOutcomeId.Should().Be(outcome);
        }

        [RespFact]
        public async Task AReplayAndAVetoedHoldLeaveTheOutcomeNoneAsync()
        {
            var replay = NewContext(4);
            await replay.ApplyResponseElevationRangeAsync();
            replay.EntityAnalysisModelInstanceEntryPayload.ResponseElevationOutcomeId.Should().Be(0);

            var vetoed = NewContext(null);
            vetoed.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptEventTestHost.Script("Release", """
                    [HoldEvent]
                    public Task<bool> Run(Context context, InlineScriptEvent<Jube.Dto.Hold.ResponseHold> e) { e.Cancel = true; return Task.FromResult(true); }
                """));
            await vetoed.ApplyResponseElevationRangeAsync();
            vetoed.EntityAnalysisModelInstanceEntryPayload.ResponseElevationOutcomeId.Should().Be(0);
        }

    }
}
