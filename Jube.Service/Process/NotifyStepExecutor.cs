/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Case;
using Jube.Case.Outbound;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.CaseDispatch;
using log4net;

namespace Jube.Service.Process
{
    public sealed class NotifyStepExecutor(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        : IStepExecutor
    {
        public const string EmailTopic = ProcessTopicCatalogue.NotifyPrefix + "email";
        public const string SmsTopic = ProcessTopicCatalogue.NotifyPrefix + "sms";
        public const string HttpTopic = ProcessTopicCatalogue.NotifyPrefix + "http";
        public const int MaximumBodyCharacters = 20_000;

        public StepIdentityMode IdentityMode => StepIdentityMode.RunAs;

        public bool Handles(string topic)
        {
            return topic is EmailTopic or SmsTopic or HttpTopic;
        }

        public async Task<StepOutcome> ExecuteAsync(StepContext context, CancellationToken token)
        {
            var topic = context.Task.TopicName;
            var body = Text(context, "body") ?? string.Empty;

            if (body.Length > MaximumBodyCharacters)
            {
                return Refused($"The body is longer than {MaximumBodyCharacters} characters.");
            }

            DispatchResult result;

            if (topic == HttpTopic)
            {
                var url = Text(context, "url");

                if (string.IsNullOrWhiteSpace(url))
                {
                    return Refused("An http step needs a 'url'.");
                }

                var method = (Text(context, "method") ?? "post").Trim().ToLowerInvariant();

                if (method is not ("get" or "post"))
                {
                    return Refused("The 'method' must be get or post.");
                }

                var guarded = GuardedHttpEndpoint.For(dynamicEnvironment);

                result = method == "post"
                    ? await guarded.PostAsync(url.Trim(), body, log, token: token).ConfigureAwait(false)
                    : await guarded.GetAsync(url.Trim(), log, token: token).ConfigureAwait(false);
            }
            else
            {
                var destination = Text(context, "to");
                var sms = topic == SmsTopic;
                var recipients = sms ? null : EmailTarget.Recipients(destination);
                var number = sms ? EmailTarget.Number(destination) : null;

                if (recipients is null && number is null)
                {
                    return Refused(sms
                        ? "The 'to' is not a telephone number."
                        : "The 'to' is not a list of valid email addresses.");
                }

                if (string.IsNullOrWhiteSpace(body))
                {
                    return Refused("A message needs a 'body'.");
                }

                result = await new Notification(log, dynamicEnvironment).TrySendAsync(sms ? 2 : 1,
                    recipients is not null ? string.Join(",", recipients) : number!,
                    EmailTarget.Subject(Text(context, "subject")), body, false, token).ConfigureAwait(false);
            }

            if (result.Ok)
            {
                return StepOutcome.Completed(new Dictionary<string, object?>
                {
                    ["sent"] = true,
                    ["status"] = result.Status,
                    ["correlationId"] = result.CorrelationId.ToString()
                });
            }

            return result.Refusal is not null
                ? StepOutcome.BpmnError(ProcessErrorCodes.GuardBlocked,
                    $"The destination was refused by policy ({result.Refusal}).")
                : StepOutcome.Failed("The message could not be sent.");
        }

        private static StepOutcome Refused(string message)
        {
            return StepOutcome.BpmnError(ProcessErrorCodes.StepRefused, message);
        }

        private static string? Text(StepContext context, string name)
        {
            return context.Task.Variables.TryGetValue(name, out var variable)
                   && variable.Type == ProcessVariableType.Text
                ? variable.Raw
                : null;
        }
    }
}
