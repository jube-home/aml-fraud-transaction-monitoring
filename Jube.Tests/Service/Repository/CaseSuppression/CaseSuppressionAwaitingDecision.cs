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
using System.Linq;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.Options;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Test.Service.Repository.CaseSuppression
{
    public static class CaseSuppressionAwaitingDecision
    {
        public static async Task LeaveAsync(DbContext db, int id)
        {
            var targets = await db.CaseSuppressionTarget.Where(w => w.CaseSuppressionId == id).ToListAsync();

            var rules = targets.Where(t => !string.IsNullOrEmpty(t.RuleName) && t.AppliedOverrideId.HasValue)
                .Select(t => t.AppliedOverrideId!.Value).ToList();

            var models = targets.Where(t => string.IsNullOrEmpty(t.RuleName) && t.AppliedOverrideId.HasValue)
                .Select(t => t.AppliedOverrideId!.Value).ToList();

            var created = await db.CaseSuppression.Where(w => w.Id == id).Select(s => s.CreatedDate).FirstAsync();

            await db.GetTable<EntityAnalysisModelActivationRuleOverrideVersion>()
                .Where(w => rules.Contains(w.EntityAnalysisModelActivationRuleOverrideId ?? 0)
                            && w.CreatedDate >= created).DeleteAsync();
            await db.EntityAnalysisModelActivationRuleOverride
                .Where(w => rules.Contains(w.Id) && w.CreatedDate >= created).DeleteAsync();
            await db.GetTable<EntityAnalysisModelOverrideVersion>()
                .Where(w => models.Contains(w.EntityAnalysisModelOverrideId ?? 0) && w.CreatedDate >= created)
                .DeleteAsync();
            await db.EntityAnalysisModelOverride.Where(w => models.Contains(w.Id) && w.CreatedDate >= created)
                .DeleteAsync();

            await db.CaseSuppressionTarget.Where(w => w.CaseSuppressionId == id)
                .Set(s => s.AppliedOverrideId, (int?)null)
                .Set(s => s.AppliedDate, (DateTime?)null)
                .UpdateAsync();

            await db.GetTable<CaseSuppressionVersion>().Where(w => w.CaseSuppressionId == id).DeleteAsync();

            await db.CaseSuppression.Where(w => w.Id == id)
                .Set(s => s.StateId, (int)CaseSuppressionState.Pending)
                .Set(s => s.DecidedDate, (DateTime?)null)
                .Set(s => s.DecidedUser, (string?)null)
                .Set(s => s.UpdatedDate, (DateTime?)null)
                .Set(s => s.UpdatedUser, (string?)null)
                .UpdateAsync();
        }
    }
}
