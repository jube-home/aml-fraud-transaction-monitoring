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
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.Dto.Options;
using Jube.Engine.BackgroundTasks.TaskStarters.Case;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.Helpers;
using log4net;

namespace Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Archiver
{
    using EntityAnalysisModel = EntityAnalysisModel.EntityAnalysisModel;

    public static class ArchiverProcessing
    {
        public static async Task ReplayCaseCreationAndArchiveStorageAsync(
            EntityAnalysisModelInstanceEntryPayload payload,
            EntityAnalysisModel entityAnalysisModel,
            JsonSerializationHelper jsonSerializationHelper,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            ILog log,
            CancellationToken token = default)
        {
            try
            {
                if (payload.ArchiveJson is not { Length: > 0 })
                {
                    var stopwatch = Stopwatch.StartNew();

                    payload.ArchiveJson =
                        BuildJsonResponses.BuildFullJson(payload, jsonSerializationHelper.ArchiveJsonSerializer);

                    Record(ArchiverStage.BuildArchiveJson, stopwatch);
                }

                var jsonString = Encoding.UTF8.GetString(payload.ArchiveJson);

                if (payload.CreateCase != null)
                {
                    var stopwatch = Stopwatch.StartNew();

                    await CaseProcessing.CreateAsync(dynamicEnvironment, payload.CreateCase, log,
                        jsonSerializationHelper, payload, token: token);

                    payload.CreateCase = null;

                    Record(ArchiverStage.CaseCreationDispatch, stopwatch);
                }

                if (!payload.EnableRdbmsArchive)
                {
                    return;
                }

                var archiveStopwatch = Stopwatch.StartNew();

                if (payload.ReprocessingArchiveBatch != null)
                {
                    payload.ReprocessingArchiveBatch.Add(payload, jsonString);
                }
                else
                {
                    await ArchiverArchiveRepository
                        .UpdateArchiveAsync(payload, jsonString, dynamicEnvironment, log, token)
                        .ConfigureAwait(false);
                }

                Record(ArchiverStage.RdbmsArchiveWrite, archiveStopwatch);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"Database Persist: General exception in processing {ex}.");

                throw;
            }

            return;

            void Record(ArchiverStage stage, Stopwatch stopwatch)
            {
                ArchiverStageRecorder.Record(entityAnalysisModel, dynamicEnvironment,
                    entityAnalysisModel.Instance.Guid, entityAnalysisModel.Instance.Name,
                    payload.EntityAnalysisModelInstanceEntryGuid, stage, stopwatch);
            }
        }
    }
}
