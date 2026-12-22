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
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Context;
    using Data.Poco;
    using Data.Repository;
    using DynamicEnvironment;
    using EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
    using log4net;

    public static class ArchiverArchiveRepository
    {
        public static async Task UpdateArchiveAsync(EntityAnalysisModelInstanceEntryPayload payload,
            string jsonString, DynamicEnvironment dynamicEnvironment, ILog log, CancellationToken token = default)
        {
            if (log.IsInfoEnabled)
            {
                log.Info(
                    $"Database Persist: Database Persist message is valid for storage with Entry GUID of {payload.EntityAnalysisModelInstanceEntryGuid}.  This is being sent for update as it is reprocess.");
            }

            var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

                var archiveRepository = new ArchiveRepository(dbContext);

                var model = new Archive
                {
                    Json = jsonString,
                    EntityAnalysisModelInstanceEntryGuid = payload.EntityAnalysisModelInstanceEntryGuid,
                    ResponseElevation = payload.ResponseElevation.Value,
                    EntityAnalysisModelActivationRuleId = payload.PrevailingEntityAnalysisModelActivationRuleId,
                    ActivationRuleCount = payload.EntityAnalysisModelActivationRuleCount,
                    EntryKeyValue = payload.EntityInstanceEntryId,
                    EntityAnalysisModelsReprocessingRuleInstanceId =
                        payload.EntityAnalysisModelReprocessingRuleInstanceId
                };

                await archiveRepository.UpdateAsync(model, token).ConfigureAwait(false);

                await new ArchiveKeyRepository(dbContext).ReplaceAsync(payload.EntityAnalysisModelInstanceEntryGuid,
                        payload.ArchiveKeys ?? [], payload.EntityAnalysisModelReprocessingRuleInstanceId, token)
                    .ConfigureAwait(false);

                await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);

                log.Error($"Database Persist: error processing payload as {ex}.");

                throw;
            }
            finally
            {
                try
                {
                    await dbContext.CloseAsync().ConfigureAwait(false);
                }
                finally
                {
                    await dbContext.DisposeAsync().ConfigureAwait(false);
                }

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Database Persist: Database Persist message is valid for storage with Entry GUID of {payload.EntityAnalysisModelInstanceEntryGuid}.  Has finished reprocess ");
                }
            }
        }
    }
}