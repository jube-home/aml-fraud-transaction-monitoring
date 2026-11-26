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

using Jube.Engine.CaseEscalation.Models;

namespace Jube.Engine.CaseEscalation
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Context;
    using Data.Poco;
    using Data.Repository;
    using Dto.Options;

    public static class CaseStatusMover
    {
        public const string AutomationUser = "Administrator";
        public const int EscalationEventTypeId = 17;

        public static async Task<bool> MoveAsync(DbContext dbContext, CaseMove move, DateTime now,
            CancellationToken token = default)
        {
            var repository = new CaseRepository(dbContext);

            var eligible = await repository.ExistsByIdCaseWorkflowStatusGuidClosedStatusIdAsync(move.CaseId,
                move.FromStatusGuid, 0, token);

            if (!eligible)
            {
                return false;
            }

            await CaseChecklistBypassSignal.RecordAsync(dbContext, move.CaseId,
                CaseChecklistBypassSignal.EscalationActor, token);

            var moved = await repository.UpdateCaseWorkflowStatusGuidAsync(move.CaseId, move.FromStatusGuid, 0,
                move.ToStatusGuid, token);

            if (moved == 0)
            {
                return false;
            }

            if (move.ReleaseLock)
            {
                await repository.UpdateLockClearedAsync(move.CaseId, token);
            }

            await new CaseStatusTransitionRepository(dbContext).EnterAsync(move.CaseId, move.CaseWorkflowGuid,
                move.ToStatusGuid, CaseTransitionEnterReason.Escalated, AutomationUser, now, token);

            await new CaseEventRepository(dbContext, AutomationUser).InsertAsync(new CaseEvent
            {
                CaseId = move.CaseId,
                CaseKey = move.CaseKey,
                CaseKeyValue = move.CaseKeyValue,
                CaseEventTypeId = EscalationEventTypeId,
                CreatedUser = AutomationUser,
                Before = move.FromStatusGuid.ToString(),
                After = move.ToStatusGuid.ToString()
            }, token);

            return true;
        }
    }
}
