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
namespace Jube.Data.Query.GetCaseOutcomeScoresQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Async;

    public class GetCaseOutcomeScoresQuery(DbContext dbContext)
    {
        public const int Maximum = 5000;

        public Task<List<GetCaseOutcomeScoresQueryDto>> ExecuteByCaseWorkflowGuidAsync(Guid caseWorkflowGuid,
            CancellationToken token = default)
        {
            return ExecuteAsync(dbContext.Case.Where(c => c.CaseWorkflowGuid == caseWorkflowGuid), token);
        }

        private Task<List<GetCaseOutcomeScoresQueryDto>> ExecuteAsync(IQueryable<Poco.Case> cases,
            CancellationToken token)
        {
            return (from c in cases
                    join s in dbContext.CaseWorkflowStatus on c.CaseWorkflowStatusGuid equals s.Guid
                    where c.ClosedStatusId == 3 && (s.Deleted == 0 || s.Deleted == null)
                                                && (s.OutcomeId == 1 || s.OutcomeId == 2)
                    orderby c.Id descending
                    select new GetCaseOutcomeScoresQueryDto
                    {
                        Json = c.Json,
                        Confirmed = s.OutcomeId == 1,
                        ClosedDate = c.ClosedDate
                    })
                .Take(Maximum)
                .ToListAsync(token);
        }
    }
}
