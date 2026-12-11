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
    using Exceptions;
    using Jube.Engine.Helpers;
    using Jube.ResilientRespConnection;
    using log4net;
    using Models;
    using StackExchange.Redis;

    public static class MessageQueueCommand
    {
        public static async Task<int> ExecuteAsync(string?[] args, TextWriter output,
            CancellationToken token = default)
        {
            MessageQueueCommandOptions options;

            try
            {
                options = MessageQueueArguments.Parse(args);
            }
            catch (MessageQueueArgumentException ex)
            {
                await output.WriteLineAsync("Message queue: " + ex.Message).ConfigureAwait(false);

                return 2;
            }

            try
            {
                if (options.ConnectionString != null)
                {
                    Environment.SetEnvironmentVariable("ConnectionString", options.ConnectionString);
                }

                if (options.RespConnectionString != null)
                {
                    Environment.SetEnvironmentVariable("RespConnectionString", options.RespConnectionString);
                }

                var dynamicEnvironment = new Jube.DynamicEnvironment.DynamicEnvironment();
                var log = LogManager.GetLogger(typeof(MessageQueueCommand));

                await using var multiplexer = await ConnectionMultiplexer
                    .ConnectAsync(dynamicEnvironment.AppSettings("RespConnectionString")).ConfigureAwait(false);
                using var connection = RespMessageQueueConnectionFactory.Create(new RespConnectionHolder(multiplexer),
                    dynamicEnvironment, log);

                if (options.SetAside)
                {
                    await new MessageQueueSetAsideCommand(dynamicEnvironment, connection, log, output)
                        .ExecuteAsync(options, token).ConfigureAwait(false);
                }
                else
                {
                    await new MessageQueueReplayCommand(dynamicEnvironment, connection, log, output)
                        .ExecuteAsync(options, token).ConfigureAwait(false);
                }

                return 0;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await output.WriteLineAsync($"Message queue: failed ({ex.GetType().Name}). {ex.Message}")
                    .ConfigureAwait(false);

                return 1;
            }
        }
    }
}
