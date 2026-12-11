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
    using Data.Poco;
    using EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;

    public static class ArchiveRowBuilder
    {
        public static Archive Build(EntityAnalysisModelInstanceEntryPayload payload, string jsonString,
            DateTime batchedDate)
        {
            return new Archive
            {
                Json = jsonString,
                EntityAnalysisModelInstanceEntryGuid = payload.EntityAnalysisModelInstanceEntryGuid,
                ResponseElevation = payload.ResponseElevation.Value,
                EntityAnalysisModelActivationRuleId = payload.PrevailingEntityAnalysisModelActivationRuleId,
                EntityAnalysisModelId = payload.EntityAnalysisModelId,
                ActivationRuleCount = payload.EntityAnalysisModelActivationRuleCount,
                EntryKeyValue = payload.EntityInstanceEntryId,
                ReferenceDate = payload.ReferenceDate,
                CreatedDate = payload.QueuedDate,
                BatchedDate = batchedDate,
                Version = 1,
                ResponseElevationOutcomeId = (short)payload.ResponseElevationOutcomeId
            };
        }
    }
}
