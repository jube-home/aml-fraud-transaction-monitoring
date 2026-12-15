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
    using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Archiver;
    using Jube.Engine.Graph.Models;
    using Jube.Engine.Helpers;
    using Jube.Engine.Helpers.Models;
    using Jube.RespMessageQueue;
    using Jube.RespMessageQueue.Models;
    using log4net;
    using MessagePack;
    using Models;

    public sealed class MessageQueueReplayCommand(
        Jube.DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        RespMessageQueueConnection connection,
        ILog log,
        TextWriter output)
    {
        private const int PageSize = 500;

        public async Task<MessageQueueReplayResult> ExecuteAsync(MessageQueueCommandOptions options,
            CancellationToken token = default)
        {
            var queue = options.Queue!.Value;
            var owner = new RespMessageQueueOwner(options.TenantRegistryId!.Value, options.EntityAnalysisModelGuid);
            var result = new MessageQueueReplayResult();

            var task = queue switch
            {
                RespMessageQueueName.Archive => ReplayAsync<EntityAnalysisModelInstanceEntryPayload>(options, owner,
                    result, token),
                RespMessageQueueName.Case => ReplayAsync<CreateCase>(options, owner, result, token),
                RespMessageQueueName.ActivationWatcher => ReplayAsync<ActivationWatcher>(options, owner, result,
                    token),
                RespMessageQueueName.Notification => ReplayAsync<Notification>(options, owner, result, token),
                RespMessageQueueName.Webhook => ReplayAsync<Webhook>(options, owner, result, token),
                RespMessageQueueName.Process => ReplayAsync<ActivationProcess>(options, owner, result, token),
                RespMessageQueueName.Tag => ReplayAsync<TagMessage>(options, owner, result, token),
                RespMessageQueueName.AsyncInvoke => ReplayAsync<AsyncInvokeMessage>(options, owner, result, token),
                RespMessageQueueName.Graph => ReplayAsync<GraphBuildMessage>(options, owner, result, token),
                RespMessageQueueName.HoldLeg => ReplayAsync<HoldLegMessage>(options, owner, result, token),
                _ => throw new ArgumentOutOfRangeException(nameof(options), queue, "Unknown queue.")
            };

            try
            {
                await task.ConfigureAwait(false);
            }
            finally
            {
                await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture,
                        $"Message queue replay: {result.Read} dead letter(s) read; {result.Replayed} replayed; {result.AlreadyArchived} dropped as already archived; {result.Duplicates} dropped as repeats; {result.RejectedAgain} rejected by the database again; {result.KeptUnreadable} kept as unreadable; {result.KeptModelRemoved} kept because the model is deleted; {result.Cleared} cleared."))
                    .ConfigureAwait(false);
            }

            return result;
        }

        private async Task ReplayAsync<T>(MessageQueueCommandOptions options, RespMessageQueueOwner owner,
            MessageQueueReplayResult result, CancellationToken token) where T : class
        {
            var queueName = options.Queue!.Value;
            var queue = new RespMessageQueue<T>(queueName, connection, () => [owner]);
            List<Guid> deadLetterGuids;
            List<EntityAnalysisModelQueueOwner> queueOwners;

            await using (var dbContext = DbContext())
            {
                deadLetterGuids = await new RespMessageQueueDeadLetterRepository(dbContext)
                    .ListDeadLetterGuidsAsync(owner.TenantRegistryId, owner.EntityAnalysisModelGuid, (short)queueName,
                        (short?)options.Reason, options.From!.Value, options.To!.Value, token).ConfigureAwait(false);

                queueOwners = await new EntityAnalysisModelRepository(dbContext).GetQueueOwnersAsync(token)
                    .ConfigureAwait(false);
            }

            result.Read = deadLetterGuids.Count;

            var models = queueOwners.Where(w => w.TenantRegistryId == owner.TenantRegistryId &&
                                                w.Guid == owner.EntityAnalysisModelGuid).ToList();
            var modelRemoved = queueName == RespMessageQueueName.AsyncInvoke && models.Count > 0 &&
                               models.All(a => a.Deleted);
            var seen = new HashSet<Guid>();

            foreach (var page in deadLetterGuids.Chunk(PageSize))
            {
                token.ThrowIfCancellationRequested();

                if (modelRemoved)
                {
                    result.KeptModelRemoved += page.Length;

                    continue;
                }

                await ReplayPageAsync(page, queue, owner, queueOwners, seen, result, token).ConfigureAwait(false);
            }
        }

        private async Task ReplayPageAsync<T>(Guid[] page, RespMessageQueue<T> queue, RespMessageQueueOwner owner,
            List<EntityAnalysisModelQueueOwner> queueOwners, HashSet<Guid> seen, MessageQueueReplayResult result,
            CancellationToken token) where T : class
        {
            List<RespMessageQueueDeadLetter> rows;

            await using (var dbContext = DbContext())
            {
                rows = await new RespMessageQueueDeadLetterRepository(dbContext)
                    .ListByDeadLetterGuidsAsync(page, token).ConfigureAwait(false);
            }

            var messages = new List<(RespMessageQueueDeadLetter Row, T Message)>(rows.Count);

            foreach (var row in rows)
            {
                var message = Read<T>(row.Body);

                if (message == null)
                {
                    result.KeptUnreadable++;

                    continue;
                }

                messages.Add((row, message));
            }

            var archived = await ArchivedAsync(messages.Select(s => s.Message)
                .OfType<EntityAnalysisModelInstanceEntryPayload>()
                .Select(s => s.EntityAnalysisModelInstanceEntryGuid), token).ConfigureAwait(false);

            var handled = new List<Guid>(messages.Count);

            try
            {
                foreach (var (row, message) in messages)
                {
                    if (message is EntityAnalysisModelInstanceEntryPayload payload)
                    {
                        var entryGuid = payload.EntityAnalysisModelInstanceEntryGuid;

                        if (archived.Contains(entryGuid))
                        {
                            result.AlreadyArchived++;
                        }
                        else if (!seen.Add(entryGuid))
                        {
                            result.Duplicates++;
                        }
                        else if (RejectedByTheDatabase(row))
                        {
                            await ArchiveAloneAsync(payload, row.Body, owner, queueOwners, result, token)
                                .ConfigureAwait(false);
                        }
                        else
                        {
                            await queue.EnqueueAsync(owner, message, token).ConfigureAwait(false);
                            result.Replayed++;
                        }
                    }
                    else
                    {
                        if (message is TagMessage tag)
                        {
                            tag.EnqueuedDate = default;
                            tag.AttemptedDate = null;
                        }

                        await queue.EnqueueAsync(owner, message, token).ConfigureAwait(false);
                        result.Replayed++;
                    }

                    handled.Add(row.DeadLetterGuid!.Value);
                }
            }
            finally
            {
                if (handled.Count > 0)
                {
                    await using var dbContext = DbContext();

                    result.Cleared += await new RespMessageQueueDeadLetterRepository(dbContext)
                        .MarkReplayedAsync([.. handled], DateTime.UtcNow, CancellationToken.None).ConfigureAwait(false);
                }
            }
        }

        private async Task ArchiveAloneAsync(EntityAnalysisModelInstanceEntryPayload payload, byte[] body,
            RespMessageQueueOwner owner, List<EntityAnalysisModelQueueOwner> queueOwners,
            MessageQueueReplayResult result, CancellationToken token)
        {
            var work = new ArchiveQueueWork(dynamicEnvironment, new JsonSerializationHelper(),
                new RespMessageQueue<CreateCase>(RespMessageQueueName.Case, connection, () => [owner]),
                new RespMessageQueueDeadLetterWriter(dynamicEnvironment, () => queueOwners, log),
                _ => null!, log,
                pendingGraphBuilds: new RespMessageQueue<GraphBuildMessage>(RespMessageQueueName.Graph, connection,
                    () => [owner]));

            await work.ProcessAsync(new RespMessageQueueBatch<EntityAnalysisModelInstanceEntryPayload>(owner,
                string.Empty, [payload], [string.Empty], [body], []), token).ConfigureAwait(false);

            var entryGuid = payload.EntityAnalysisModelInstanceEntryGuid;

            if (payload.EnableRdbmsArchive &&
                (await ArchivedAsync([entryGuid], token).ConfigureAwait(false)).Count == 0)
            {
                result.RejectedAgain++;
            }
            else
            {
                result.Replayed++;
            }
        }

        private static bool RejectedByTheDatabase(RespMessageQueueDeadLetter row)
        {
            return row.ReasonId is (short)RespMessageQueueDeadLetterReason.IntegrityViolation
                or (short)RespMessageQueueDeadLetterReason.DataRejected;
        }

        private T? Read<T>(byte[]? body) where T : class
        {
            if (body == null)
            {
                return null;
            }

            try
            {
                return MessagePackSerializer.Deserialize<T>(body, connection.Options.SerializerOptions);
            }
            catch (MessagePackSerializationException)
            {
                return null;
            }
        }

        private async Task<HashSet<Guid>> ArchivedAsync(IEnumerable<Guid> entryGuids, CancellationToken token)
        {
            var guids = entryGuids.Distinct().ToArray();

            if (guids.Length == 0)
            {
                return [];
            }

            await using var dbContext = DbContext();

            return
            [
                .. await new ArchiveRepository(dbContext)
                    .GetExistingEntityAnalysisModelInstanceEntryGuidsAsync(guids, token).ConfigureAwait(false)
            ];
        }

        private DbContext DbContext()
        {
            return DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log, 0);
        }
    }
}