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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.RespMessageQueue.Models;
using FluentAssertions.Execution;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Test.Audit.Pipeline.Support;
using Jube.Test.Infrastructure;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;

namespace Jube.Test.Audit.Pipeline.ActivationRules
{
    [Trait("Category", "Unit")]
    public sealed class ResponseElevationRangeNotificationAuditTests
    {
        private static Task<List<Notification>> TakeAsync(Context context)
        {
            return TestRespMessageQueues.TakeAllAsync(
                context.EntityAnalysisModel.ConcurrentQueues.PendingNotifications,
                new RespMessageQueueOwner(7, context.EntityAnalysisModel.Instance.Guid));
        }

        [RespFact]
        public async Task NothingIsQueuedWhenNotificationIsGloballyDisabledAsync()
        {
            var context = AuditElevationRangeContext.Create(5,
                [AuditElevationRangeContext.NotifyingRange(5, 5)],
                new Dictionary<string, string>
                    { ["EnableNotification"] = "False", ["ActivationRuleIdempotency"] = "True" });

            await context.ApplyResponseElevationRangeAsync();

            using var scope = new AssertionScope();
            (await TakeAsync(context)).Should().BeEmpty();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Name.Should().Be("Range");
        }

        [RespFact]
        public async Task ARangeWithNeitherNotificationNorEndpointNamesTheElevationAndQueuesNothingAsync()
        {
            var range = AuditElevationRangeContext.NotifyingRange(5, 5);
            range.EnableNotification = false;
            var context = AuditElevationRangeContext.Create(5, [range],
                new Dictionary<string, string> { ["EnableNotification"] = "True", ["AMQP"] = "False" });

            await context.ApplyResponseElevationRangeAsync();

            using var scope = new AssertionScope();
            (await TakeAsync(context)).Should().BeEmpty();
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Name.Should().Be("Range");
        }

        [RespFact]
        public async Task AnEnabledNotificationIsQueuedOnceWithTheConfiguredDestinationSubjectBodyAndTypeAsync()
        {
            var context = AuditElevationRangeContext.Create(5, [AuditElevationRangeContext.NotifyingRange(5, 5)],
                new Dictionary<string, string>
                {
                    ["EnableNotification"] = "True", ["AMQP"] = "False", ["ActivationRuleIdempotency"] = "False"
                });

            await context.ApplyResponseElevationRangeAsync();

            var queued = await TakeAsync(context);
            using var scope = new AssertionScope();
            queued.Should().ContainSingle();
            queued[0].NotificationDestination.Should().Be("ops@example.test");
            queued[0].NotificationSubject.Should().Be("S");
            queued[0].NotificationBody.Should().Be("B");
            queued[0].NotificationTypeId.Should().Be(1);
        }

        [RespFact]
        public async Task WithIdempotencyOnTheSameEntryAndRangeQueuesOnlyOneNotificationAsync()
        {
            var context = AuditElevationRangeContext.Create(5, [AuditElevationRangeContext.NotifyingRange(5, 5)],
                new Dictionary<string, string>
                {
                    ["EnableNotification"] = "True", ["AMQP"] = "False", ["ActivationRuleIdempotency"] = "True"
                });

            await context.ApplyResponseElevationRangeAsync();
            await context.ApplyResponseElevationRangeAsync();

            (await TakeAsync(context)).Should().ContainSingle();
        }

        [RespFact]
        public async Task TheNotificationClaimIsIndependentOfTheCaseCreationClaimForTheSameGuidAsync()
        {
            var range = AuditElevationRangeContext.NotifyingRange(5, 5);
            var context = AuditElevationRangeContext.Create(5, [range],
                new Dictionary<string, string>
                {
                    ["EnableNotification"] = "True", ["AMQP"] = "False", ["ActivationRuleIdempotency"] = "True"
                });

            var caseClaimed = await context.ClaimActivationAsync(
                context.EntityAnalysisModel.Services.CacheService.CacheActivationCaseIdempotencyRepository,
                range.Guid);

            await context.ApplyResponseElevationRangeAsync();

            using var scope = new AssertionScope();
            caseClaimed.Should().BeTrue();
            (await TakeAsync(context)).Should().ContainSingle();
        }

        [RespFact]
        public async Task
            PayloadAndAbstractionTokensAreReplacedInDestinationSubjectAndBodyAndUnknownTokensAreLeftAsTypedAsync()
        {
            var range = AuditElevationRangeContext.NotifyingRange(5, 5);
            range.NotificationDestination = "[@Payload.AccountId@]@example.test";
            range.NotificationSubject = "Alert [@Payload.AccountId@]";
            range.NotificationBody = "v=[@Abstraction.Velocity@] x=[@Payload.Missing@]";
            var context = AuditElevationRangeContext.Create(5, [range],
                new Dictionary<string, string> { ["EnableNotification"] = "True", ["AMQP"] = "False" });
            context.EntityAnalysisModelInstanceEntryPayload.Payload.Add("AccountId", "ACC-9");
            context.EntityAnalysisModelInstanceEntryPayload.Abstraction["Velocity"] = 3.5;

            await context.ApplyResponseElevationRangeAsync();

            var queued = await TakeAsync(context);
            using var scope = new AssertionScope();
            queued.Should().ContainSingle();
            queued[0].NotificationDestination.Should().Be("ACC-9@example.test");
            queued[0].NotificationSubject.Should().Be("Alert ACC-9");
            queued[0].NotificationBody.Should().Be("v=3.5 x=[@Payload.Missing@]");
        }
    }
}