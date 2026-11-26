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
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.Options;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Query.GetCaseEscalationCandidatesQuery
{
    public class GetCaseEscalationCandidatesQuery(DbContext dbContext)
    {
        public Task<List<Case>> ExecuteAsync(CaseWorkflowStatus source, int? resolutionTargetMinutes, DateTime now,
            int take, CancellationToken token = default)
        {
            return Matching(source, resolutionTargetMinutes, now).OrderBy(o => o.CreatedDate).Take(take)
                .ToListAsync(token);
        }

        private IQueryable<Case> Matching(CaseWorkflowStatus source, int? resolutionTargetMinutes, DateTime now)
        {
            var open = dbContext.Case.Where(c => c.CaseWorkflowStatusGuid == source.Guid && c.ClosedStatusId == 0);
            var threshold = source.EscalationThreshold.GetValueOrDefault();

            switch ((CaseEscalationTrigger)source.EscalationTriggerId.GetValueOrDefault())
            {
                case CaseEscalationTrigger.TimeInStatus:
                    var enteredBefore = now.AddMinutes(-threshold);
                    var statusGuid = source.Guid;

                    return open.Where(c => dbContext.CaseStatusTransition.Any(t => t.CaseId == c.Id
                        && t.ExitedDate == null && t.CaseWorkflowStatusGuid == statusGuid
                        && t.EnteredDate <= enteredBefore));

                case CaseEscalationTrigger.ResolutionTargetBreached:
                    if (!resolutionTargetMinutes.HasValue)
                    {
                        return open.Where(c => false);
                    }

                    var createdBefore = now.AddMinutes(-resolutionTargetMinutes.Value);

                    return open.Where(c => c.CreatedDate <= createdBefore);

                case CaseEscalationTrigger.LaneAtLeastUrgent:
                    var lane = (byte)Math.Clamp(threshold, 1, 3);

                    return open.Where(c => dbContext.CaseRiskAssessment.Any(a => a.CaseId == c.Id
                        && a.Sequence == dbContext.CaseRiskAssessment.Where(x => x.CaseId == c.Id)
                            .Max(x => x.Sequence)
                        && a.LaneId <= lane));

                case CaseEscalationTrigger.PriorityAtLeast:
                    return open.Where(c => dbContext.CaseRiskAssessment.Any(a => a.CaseId == c.Id
                        && a.Sequence == dbContext.CaseRiskAssessment.Where(x => x.CaseId == c.Id)
                            .Max(x => x.Sequence)
                        && a.Priority >= threshold));

                case CaseEscalationTrigger.DeadlineOverdue:
                    return open.Where(c => dbContext.CaseRiskAssessment.Any(a => a.CaseId == c.Id
                        && a.Sequence == dbContext.CaseRiskAssessment.Where(x => x.CaseId == c.Id)
                            .Max(x => x.Sequence)
                        && a.DeadlineBreached == 1));

                default:
                    return open.Where(c => false);
            }
        }
    }
}
