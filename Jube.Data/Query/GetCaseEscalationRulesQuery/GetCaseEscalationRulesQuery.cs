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
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Query.GetCaseEscalationRulesQuery
{
    public class GetCaseEscalationRulesQuery(DbContext dbContext)
    {
        public async Task<List<GetCaseEscalationRulesQueryDto>> ExecuteAsync(CancellationToken token = default)
        {
            var rules = await (from s in dbContext.CaseWorkflowStatus
                where s.Active == 1
                      && (s.Deleted == 0 || s.Deleted == null)
                      && s.EscalationTriggerId != null
                      && s.EscalationTargetCaseWorkflowStatusGuid != null
                      && (s.CaseWorkflow.Deleted == 0 || s.CaseWorkflow.Deleted == null)
                      && (s.CaseWorkflow.EntityAnalysisModel.Deleted == 0
                          || s.CaseWorkflow.EntityAnalysisModel.Deleted == null)
                select new GetCaseEscalationRulesQueryDto
                {
                    Source = s,
                    ResolutionTargetMinutes = s.CaseWorkflow.ResolutionTargetMinutes
                }).ToListAsync(token);

            if (rules.Count == 0)
            {
                return rules;
            }

            var targetGuids = rules.Select(s => s.Source.EscalationTargetCaseWorkflowStatusGuid.Value).Distinct()
                .ToList();

            var targets = await dbContext.CaseWorkflowStatus
                .Where(w => targetGuids.Contains(w.Guid) && w.Active == 1 && (w.Deleted == 0 || w.Deleted == null))
                .ToListAsync(token);

            foreach (var rule in rules)
            {
                rule.Target = targets.FirstOrDefault(f =>
                    f.Guid == rule.Source.EscalationTargetCaseWorkflowStatusGuid
                    && f.CaseWorkflowId == rule.Source.CaseWorkflowId);
            }

            return rules;
        }
    }
}
