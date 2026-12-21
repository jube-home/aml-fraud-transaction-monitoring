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
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Newtonsoft.Json;
using RabbitMQ.Client;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules
{
    public static class ActivationRuleLegacyNotificationExtensions
    {
        public static bool SendsItsOwnNotification(byte? enableNotification, Guid? notificationCarriedToRangeGuid,
            string notificationDestination)
        {
            return enableNotification == 1 && notificationCarriedToRangeGuid == null
                                           && !string.IsNullOrWhiteSpace(notificationDestination);
        }

        public static async Task ActivationRuleLegacyNotificationAsync(this Context context,
            EntityAnalysisModelActivationRule evaluateActivationRule, bool suppressed)
        {
            if (!evaluateActivationRule.LegacyNotification || suppressed
                                                           || !context.Effects.Allows(ReplayEffect
                                                               .ResponseElevationRangeActions))
            {
                return;
            }

            if (!context.Environment.AppSettings("EnableNotification")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                context.TraceLog(
                    $"has not sent the version 1 notification of activation rule {evaluateActivationRule.Id} as notification is disabled.");

                return;
            }

            if (context.Environment.AppSettings("ActivationRuleIdempotency")
                    .Equals("True", StringComparison.OrdinalIgnoreCase)
                && !await context.ClaimActivationAsync(context.EntityAnalysisModel.Services.CacheService
                        .CacheActivationNotificationIdempotencyRepository, evaluateActivationRule.Guid)
                    .ConfigureAwait(false))
            {
                context.TraceLog(
                    $"activation rule guid {evaluateActivationRule.Guid} has failed notification idempotency check.");

                return;
            }

            var payload = context.EntityAnalysisModelInstanceEntryPayload;

            var notification = new Notification
            {
                NotificationBody = payload.ReplaceTokens(evaluateActivationRule.NotificationBody),
                NotificationDestination = payload.ReplaceTokens(evaluateActivationRule.NotificationDestination),
                NotificationSubject = payload.ReplaceTokens(evaluateActivationRule.NotificationSubject),
                NotificationTypeId = evaluateActivationRule.NotificationTypeId ?? (int)NotificationType.Email,
                TenantRegistryId = context.EntityAnalysisModel.Instance.TenantRegistryId,
                EntityAnalysisModelGuid = context.EntityAnalysisModel.Instance.Guid
            };

            if (context.Environment.AppSettings("AMQP").Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                var jsonString = JsonConvert.SerializeObject(notification,
                    context.EntityAnalysisModel.JsonSerializationHelper.DefaultJsonSerializerSettingsSettings);

                context.EntityAnalysisModel.Services.RabbitMqChannel.BasicPublish("", "jubeNotifications", null,
                    Encoding.UTF8.GetBytes(jsonString));

                context.TraceLog(
                    $"has sent the version 1 notification of activation rule {evaluateActivationRule.Id} to the notification dispatcher.");

                return;
            }

            await context.EntityAnalysisModel.ConcurrentQueues.PendingNotifications
                .EnqueueAsync(context.QueueOwner(), notification, CancellationToken.None).ConfigureAwait(false);

            context.TraceLog($"has queued the version 1 notification of activation rule {evaluateActivationRule.Id}.");
        }
    }
}