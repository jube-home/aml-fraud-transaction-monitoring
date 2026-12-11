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
namespace Jube.Data.Query.MarkCaseRiskRecheckByEntityKeyQuery
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Jube.Dto.Options;
    using LinqToDB;

    public class MarkCaseRiskRecheckByEntityKeyQuery(DbContext dbContext)
    {
        public Task<int> ExecuteAsync(int tenantRegistryId, string keyName, string keyValue, CaseRiskTrigger trigger,
            CancellationToken token = default)
        {
            var triggerId = (byte?)trigger;

            var workflows = dbContext.CaseWorkflow
                .Where(w => w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId)
                .Select(w => w.Guid);

            return dbContext.Case.Where(w => w.CaseKey == keyName && w.CaseKeyValue == keyValue
                                                                  && workflows.Contains(w.CaseWorkflowGuid)
                                                                  && (w.ClosedStatusId == 0 || w.ClosedStatusId == 1))
                .Set(s => s.RiskCheckedDate, (DateTime?)null)
                .Set(s => s.RiskRecheckTriggerId, triggerId)
                .UpdateAsync(token);
        }
    }
}
