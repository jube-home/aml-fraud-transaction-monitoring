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

namespace Jube.CLI.MessageQueue
{
    using System.Globalization;
    using Exceptions;
    using Jube.Engine.Helpers.Models;
    using Jube.RespMessageQueue.Models;
    using Models;

    public static class MessageQueueArguments
    {
        public const string ReplayFunction = "message-queue-replay";
        public const string SetAsideFunction = "message-queue-set-aside";

        public static bool IsMessageQueueFunction(string? argument)
        {
            return argument is ReplayFunction or SetAsideFunction;
        }

        public static MessageQueueCommandOptions Parse(string?[] args)
        {
            var start = Array.FindIndex(args, IsMessageQueueFunction);

            if (start < 0)
            {
                throw new MessageQueueArgumentException("No message queue function was passed.");
            }

            var options = new MessageQueueCommandOptions { SetAside = args[start] == SetAsideFunction };

            for (var i = 0; i < args.Length; i++)
            {
                if (i == start)
                {
                    continue;
                }

                var name = args[i];
                var value = i + 1 < args.Length ? args[i + 1] : null;

                if (string.IsNullOrEmpty(value))
                {
                    throw new MessageQueueArgumentException($"No value was passed after {name}.");
                }

                Apply(options, name, value);
                i++;
            }

            Validate(options);

            return options;
        }

        private static void Apply(MessageQueueCommandOptions options, string? name, string value)
        {
            switch (name)
            {
                case "-cs":
                    options.ConnectionString = value;
                    break;
                case "--resp":
                    options.RespConnectionString = value;
                    break;
                case "--tenant":
                    options.TenantRegistryId = Number(name, value);
                    break;
                case "--model":
                    options.EntityAnalysisModelGuid = Guid.TryParse(value, out var model)
                        ? model
                        : throw new MessageQueueArgumentException($"--model must be the model's guid, not '{value}'.");
                    break;
                case "--queue":
                    options.Queue = Named<RespMessageQueueName>(name, value);
                    break;
                case "--reason":
                    options.Reason = Named<RespMessageQueueDeadLetterReason>(name, value);
                    break;
                case "--from":
                    options.From = Date(name, value);
                    break;
                case "--to":
                    options.To = Date(name, value);
                    break;
                case "--messages":
                    options.Messages = Number(name, value);
                    break;
                default:
                    throw new MessageQueueArgumentException($"{name} is not a message queue argument.");
            }
        }

        private static void Validate(MessageQueueCommandOptions options)
        {
            if (options.TenantRegistryId == null)
            {
                throw new MessageQueueArgumentException("--tenant is required.");
            }

            switch (options.Queue)
            {
                case null:
                    throw new MessageQueueArgumentException("--queue is required.");
                case RespMessageQueueName.Tag when options.EntityAnalysisModelGuid != null:
                    throw new MessageQueueArgumentException("The Tag queue belongs to a tenant: do not pass --model.");
                case not RespMessageQueueName.Tag when options.EntityAnalysisModelGuid == null:
                    throw new MessageQueueArgumentException("--model is required.");
            }

            if (options.SetAside)
            {
                if (options.Messages is null or < 1)
                {
                    throw new MessageQueueArgumentException("--messages is required and must be 1 or more.");
                }
            }
            else if (options.From == null || options.To == null)
            {
                throw new MessageQueueArgumentException("--from and --to are required, in UTC.");
            }
        }

        private static int Number(string name, string value)
        {
            return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                ? number
                : throw new MessageQueueArgumentException($"{name} must be a whole number, not '{value}'.");
        }

        private static T Named<T>(string name, string value) where T : struct, Enum
        {
            return Enum.TryParse<T>(value, true, out var parsed) && Enum.IsDefined(parsed)
                ? parsed
                : throw new MessageQueueArgumentException(
                    $"{name} must be one of {string.Join(", ", Enum.GetNames<T>())}, not '{value}'.");
        }

        private static DateTime Date(string name, string value)
        {
            return DateTime.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var date)
                ? DateTime.SpecifyKind(date, DateTimeKind.Unspecified)
                : throw new MessageQueueArgumentException($"{name} must be a date and time in UTC, not '{value}'.");
        }
    }
}
