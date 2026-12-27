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

namespace Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Archiver
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Context;
    using Data.Poco;
    using Data.Repository;
    using Dto.Options;
    using EntityAnalysisModelInvoke.Models.CaseManagement;
    using EntityAnalysisModelInvoke.Models.Payload;
    using EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
    using Jube.Engine.Graph.Models;
    using Jube.Engine.Helpers;
    using Jube.Engine.Helpers.Models;
    using log4net;
    using RespMessageQueue;
    using RespMessageQueue.Models;
    using EntityAnalysisModel = EntityAnalysisModel.EntityAnalysisModel;

    public class ArchiveQueueWork(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        JsonSerializationHelper jsonSerializationHelper,
        RespMessageQueue<CreateCase> pendingCases,
        RespMessageQueueDeadLetterWriter deadLetters,
        Func<int, EntityAnalysisModel> findModel,
        ILog log,
        TimeSpan? initialBackoff = null,
        RespMessageQueue<GraphBuildMessage> pendingGraphBuilds = null)
    {
        public async Task ProcessAsync(RespMessageQueueBatch<EntityAnalysisModelInstanceEntryPayload> batch,
            CancellationToken token = default)
        {
            if (batch.Unreadable.Count > 0)
            {
                await deadLetters.WriteAsync(RespMessageQueueName.Archive, batch.Owner,
                    RespMessageQueueDeadLetterReason.Undeserialisable,
                    [.. batch.Unreadable.Select(body => (body, (Guid?)null))], null, token).ConfigureAwait(false);
            }

            var readableBodies = batch.Bodies
                .Where(body => !batch.Unreadable.Any(unreadable => ReferenceEquals(unreadable, body)));

            var messages = batch.Items.Zip(readableBodies, (payload, body) => (Payload: payload, Body: body))
                .DistinctBy(message => message.Payload.EntityAnalysisModelInstanceEntryGuid)
                .Select(message => (message.Payload, message.Body, Json: BuildJson(message.Payload)))
                .ToList();

            if (messages.Count == 0)
            {
                return;
            }

            var rejected = new HashSet<Guid>();
            var rdbms = messages.Where(w => w.Payload.EnableRdbmsArchive).ToList();

            if (rdbms.Count > 0)
            {
                var stopwatch = Stopwatch.StartNew();
                var alreadyArchived = new HashSet<Guid>();

                try
                {
                    try
                    {
                        await WriteAsync(rdbms, token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (RespMessageQueueFailure.SqlState(ex) ==
                                               RespMessageQueueFailure.UniqueViolation)
                    {
                        alreadyArchived = await ExistingAsync(
                        [
                            .. rdbms.Select(s => s.Payload.EntityAnalysisModelInstanceEntryGuid)
                        ], token).ConfigureAwait(false);

                        await WriteAsync([
                                .. rdbms.Where(w =>
                                    !alreadyArchived.Contains(w.Payload.EntityAnalysisModelInstanceEntryGuid))
                            ], token)
                            .ConfigureAwait(false);
                    }
                }
                catch (Exception ex) when (RespMessageQueueFailure.IsPermanent(ex))
                {
                    var remaining = messages.Where(w =>
                        !alreadyArchived.Contains(w.Payload.EntityAnalysisModelInstanceEntryGuid)).ToList();

                    await deadLetters.WriteAsync(RespMessageQueueName.Archive, batch.Owner,
                            RespMessageQueueFailure.Reason(ex).GetValueOrDefault(),
                            [
                                .. remaining.Select(s =>
                                    (s.Body, (Guid?)s.Payload.EntityAnalysisModelInstanceEntryGuid))
                            ], ex, token)
                        .ConfigureAwait(false);

                    rejected = [.. remaining.Select(s => s.Payload.EntityAnalysisModelInstanceEntryGuid)];
                }

                var first = rdbms[0].Payload;

                ArchiverStageRecorder.Record(findModel(first.EntityAnalysisModelId), dynamicEnvironment,
                    first.EntityAnalysisModelGuid, first.EntityAnalysisModelName, null,
                    ArchiverStage.BulkCopyArchiveBuffer, stopwatch);
            }

            var committed = messages
                .Where(w => !rejected.Contains(w.Payload.EntityAnalysisModelInstanceEntryGuid)).ToList();

            foreach (var (payload, _, json) in committed.Where(w => w.Payload.CreateCase != null))
            {
                var stopwatch = Stopwatch.StartNew();
                payload.CreateCase.Json = json;

                await EnqueueAfterCommitAsync(pendingCases, batch.Owner, payload.CreateCase,
                        $"the case message of entry {payload.CreateCase.EntityAnalysisModelInstanceEntryGuid}", token)
                    .ConfigureAwait(false);

                ArchiverStageRecorder.Record(findModel(payload.EntityAnalysisModelId), dynamicEnvironment,
                    payload.EntityAnalysisModelGuid, payload.EntityAnalysisModelName,
                    payload.EntityAnalysisModelInstanceEntryGuid, ArchiverStage.CaseCreationDispatch, stopwatch);
            }

            var graphEntries = committed
                .Where(w => w.Payload.EnableRdbmsArchive)
                .SelectMany(s => s.Payload.ArchiveKeys ?? [])
                .Select(k => k.EntityAnalysisModelInstanceEntryGuid)
                .Distinct()
                .ToArray();

            if (pendingGraphBuilds != null && graphEntries.Length > 0)
            {
                await EnqueueAfterCommitAsync(pendingGraphBuilds, batch.Owner,
                        new GraphBuildMessage { EntryGuids = graphEntries }, "the graph build message", token)
                    .ConfigureAwait(false);
            }
        }

        private string BuildJson(EntityAnalysisModelInstanceEntryPayload payload)
        {
            var stopwatch = Stopwatch.StartNew();

            var json = Encoding.UTF8.GetString(
                BuildJsonResponses.BuildFullJson(payload, jsonSerializationHelper.ArchiveJsonSerializer));

            ArchiverStageRecorder.Record(findModel(payload.EntityAnalysisModelId), dynamicEnvironment,
                payload.EntityAnalysisModelGuid, payload.EntityAnalysisModelName,
                payload.EntityAnalysisModelInstanceEntryGuid, ArchiverStage.BuildArchiveJson, stopwatch);

            return json;
        }

        private async Task WriteAsync(
            List<(EntityAnalysisModelInstanceEntryPayload Payload, byte[] Body, string Json)> messages,
            CancellationToken token)
        {
            if (messages.Count == 0)
            {
                return;
            }

            var batchedDate = DateTime.UtcNow;
            var rows = new List<Archive>(messages.Count);

            foreach (var (payload, _, json) in messages)
            {
                var stopwatch = Stopwatch.StartNew();

                rows.Add(ArchiveRowBuilder.Build(payload, json, batchedDate));

                ArchiverStageRecorder.Record(findModel(payload.EntityAnalysisModelId), dynamicEnvironment,
                    payload.EntityAnalysisModelGuid, payload.EntityAnalysisModelName,
                    payload.EntityAnalysisModelInstanceEntryGuid, ArchiverStage.RdbmsArchiveWrite, stopwatch);
            }

            var archiveKeys = ArchiveKeyRepository.KeepLast(messages.SelectMany(s => s.Payload.ArchiveKeys ?? []));

            await using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log, 0);

            dbContext.CommandTimeout = 0;

            await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

            try
            {
                await new ArchiveRepository(dbContext).BulkCopyAsync(rows, token).ConfigureAwait(false);

                if (archiveKeys.Count > 0)
                {
                    await new ArchiveKeyRepository(dbContext).BulkCopyAsync(archiveKeys, token)
                        .ConfigureAwait(false);
                }

                await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);
            }
            catch
            {
                try
                {
                    await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Warn($"Database Persist: the rollback failed ({ex.GetType().Name}).");
                }

                throw;
            }
        }

        private async Task<HashSet<Guid>> ExistingAsync(Guid[] entryGuids, CancellationToken token)
        {
            await using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log, 0);

            return
            [
                .. await new ArchiveRepository(dbContext)
                    .GetExistingEntityAnalysisModelInstanceEntryGuidsAsync(entryGuids, token).ConfigureAwait(false)
            ];
        }

        private async Task EnqueueAfterCommitAsync<T>(RespMessageQueue<T> queue, RespMessageQueueOwner owner,
            T message, string description, CancellationToken token)
        {
            var backoff = initialBackoff ?? RespMessageQueueRelay.DefaultInitialBackoff;

            while (true)
            {
                try
                {
                    await queue.EnqueueAsync(owner, message, token).ConfigureAwait(false);

                    return;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.Error(
                        $"Database Persist: {description} could not be queued ({ex.GetType().Name}); trying again.");

                    await Task.Delay(backoff, token).ConfigureAwait(false);

                    var doubled = backoff + backoff;
                    backoff = doubled < RespMessageQueueRelay.DefaultMaximumBackoff
                        ? doubled
                        : RespMessageQueueRelay.DefaultMaximumBackoff;
                }
            }
        }
    }
}