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
    using Dto.Options;
    using Observability;
    using Observability.Models;

    using EntityAnalysisModel = EntityAnalysisModel.EntityAnalysisModel;

    public static class ArchiverStageRecorder
    {
        public static void Record(EntityAnalysisModel entityAnalysisModel,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, Guid entityAnalysisModelGuid,
            string entityAnalysisModelName, Guid? entryGuid, ArchiverStage stage, Stopwatch stopwatch)
        {
            var duration = (long)(stopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency));
            var stageName = stage.ToString();

            entityAnalysisModel?.ArchiverStagePerformanceCounters.Record(stageName, duration);

            EngineDiagnostics.ArchiverStageDuration.Record(duration / 1000.0,
                new KeyValuePair<string, object>("stage", stageName));

            var warnThresholdMicroseconds =
                int.Parse(dynamicEnvironment.AppSettings("ArchiverWarnThresholdMilliseconds")) * 1000L;

            if (duration < warnThresholdMicroseconds)
            {
                return;
            }

            ArchiverWarningCapture.Enqueue(new ArchiverWarningCaptureRecord(
                DateTime.UtcNow, entityAnalysisModelGuid, entityAnalysisModelName, entryGuid, stage, duration));

            EngineDiagnostics.ArchiverWarnCount.Add(1, new KeyValuePair<string, object>("stage", stageName));
        }
    }
}
