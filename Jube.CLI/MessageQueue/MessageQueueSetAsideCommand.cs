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
    using Jube.Data.Context;
    using Jube.Data.Poco;
    using Jube.Data.Repository;
    using Jube.Data.Repository.Models;
    using Jube.Engine.BackgroundTasks.TaskStarters.Models;
    using Jube.Engine.EntityAnalysisModelInvoke.Models;
    using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
    using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
    using Jube.Engine.Graph.Models;
    using Jube.Engine.Helpers;
    using Jube.Engine.Helpers.Models;
    using Jube.RespMessageQueue;
    using Jube.RespMessageQueue.Models;
    using log4net;
    using MessagePack;
    using Models;

    public sealed class MessageQueueSetAsideCommand(
        Jube.DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        RespMessageQueueConnection connection,
        ILog log,
        TextWriter output)
    {
        private const int PageSize = 500;

        public async Task<int> ExecuteAsync(MessageQueueCommandOptions options, CancellationToken token = default)
        {
            var queue = options.Queue!.Value;
            var owner = new RespMessageQueueOwner(options.TenantRegistryId!.Value, options.EntityAnalysisModelGuid);
            var messages = options.Messages!.Value;

            var setAside = await (queue switch
            {
                RespMessageQueueName.Archive => SetAsideAsync<EntityAnalysisModelInstanceEntryPayload>(queue, owner,
                    messages, m => m.EntityAnalysisModelInstanceEntryGuid, token),
                RespMessageQueueName.Case => SetAsideAsync<CreateCase>(queue, owner, messages,
                    m => m.EntityAnalysisModelInstanceEntryGuid, token),
                RespMessageQueueName.ActivationWatcher => SetAsideAsync<ActivationWatcher>(queue, owner, messages,
                    _ => null, token),
                RespMessageQueueName.Notification => SetAsideAsync<Notification>(queue, owner, messages,
                    m => m.EntityAnalysisModelInstanceEntryGuid, token),
                RespMessageQueueName.Webhook => SetAsideAsync<Webhook>(queue, owner, messages,
                    m => m.EntityAnalysisModelInstanceEntryGuid, token),
                RespMessageQueueName.Process => SetAsideAsync<ActivationProcess>(queue, owner, messages,
                    m => m.EntityAnalysisModelInstanceEntryGuid, token),
                RespMessageQueueName.Tag => SetAsideAsync<TagMessage>(queue, owner, messages,
                    m => m.EntityAnalysisModelInstanceEntryGuid, token),
                RespMessageQueueName.AsyncInvoke => SetAsideAsync<AsyncInvokeMessage>(queue, owner, messages,
                    m => m.EntityAnalysisModelInstanceEntryGuid, token),
                RespMessageQueueName.Graph => SetAsideAsync<GraphBuildMessage>(queue, owner, messages, _ => null,
                    token),
                RespMessageQueueName.HoldLeg => SetAsideAsync<HoldLegMessage>(queue, owner, messages,
                    m => m.EntityAnalysisModelInstanceEntryGuid, token),
                _ => throw new ArgumentOutOfRangeException(nameof(options), queue, "Unknown queue.")
            }).ConfigureAwait(false);

            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                    $"Message queue set aside: {setAside} message(s) of the {queue} queue moved to the dead letter table."))
                .ConfigureAwait(false);

            return setAside;
        }

        private async Task<int> SetAsideAsync<T>(RespMessageQueueName name, RespMessageQueueOwner owner, int messages,
            Func<T, Guid?> entryGuid, CancellationToken token)
        {
            var queue = new RespMessageQueue<T>(name, connection, () => [owner]);
            List<EntityAnalysisModelQueueOwner> queueOwners;

            await using (var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                             dynamicEnvironment.AppSettings("ConnectionString"), log, 0))
            {
                queueOwners = await new EntityAnalysisModelRepository(dbContext).GetQueueOwnersAsync(token)
                    .ConfigureAwait(false);
            }

            var writer = new RespMessageQueueDeadLetterWriter(dynamicEnvironment, () => queueOwners, log);
            var setAside = 0;

            while (setAside < messages)
            {
                var batch = await queue.TryDequeueAsync(owner, Math.Min(PageSize, messages - setAside), token)
                    .ConfigureAwait(false);

                if (batch.IsEmpty)
                {
                    break;
                }

                try
                {
                    await writer.WriteAsync(name, owner, RespMessageQueueDeadLetterReason.SetAsideByOperator,
                            [.. batch.Bodies.Select(body => (body, EntryGuid(body, entryGuid)))], null, token)
                        .ConfigureAwait(false);
                }
                catch
                {
                    await queue.NackAsync(batch, true, CancellationToken.None).ConfigureAwait(false);

                    throw;
                }

                await queue.AckAsync(batch, CancellationToken.None).ConfigureAwait(false);
                setAside += batch.Bodies.Count;
            }

            return setAside;
        }

        private Guid? EntryGuid<T>(byte[] body, Func<T, Guid?> entryGuid)
        {
            try
            {
                return entryGuid(MessagePackSerializer.Deserialize<T>(body, connection.Options.SerializerOptions));
            }
            catch (MessagePackSerializationException)
            {
                return null;
            }
        }
    }
}