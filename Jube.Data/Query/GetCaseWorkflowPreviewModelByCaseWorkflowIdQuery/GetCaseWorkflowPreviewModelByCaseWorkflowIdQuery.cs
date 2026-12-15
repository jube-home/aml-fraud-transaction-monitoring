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

namespace Jube.Data.Query.GetCaseWorkflowPreviewModelByCaseWorkflowIdQuery
{
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB.Async;
    using Models;

    public class GetCaseWorkflowPreviewModelByCaseWorkflowIdQuery(
        DbContext dbContext,
        int tenantRegistryId,
        string userName)
    {
        public async Task<CaseWorkflowPreviewModel> ExecuteAsync(int caseWorkflowId,
            CancellationToken token = default)
        {
            var modelId = await (
                    from w in dbContext.CaseWorkflow
                    join m in dbContext.EntityAnalysisModel on w.EntityAnalysisModelId equals m.Id
                    where w.Id == caseWorkflowId
                          && (w.Deleted == 0 || w.Deleted == null)
                          && m.TenantRegistryId == tenantRegistryId
                          && (m.Deleted == 0 || m.Deleted == null)
                          && (!dbContext.EntityAnalysisModelRole.Any(g =>
                                  g.EntityAnalysisModelGuid == m.Guid && (g.Deleted == 0 || g.Deleted == null))
                              || dbContext.EntityAnalysisModelRole.Any(g =>
                                  g.EntityAnalysisModelGuid == m.Guid && (g.Deleted == 0 || g.Deleted == null)
                                                                      && dbContext.RoleRegistry.Any(r =>
                                                                          r.Guid == g.RoleRegistryGuid &&
                                                                          r.TenantRegistryId == tenantRegistryId
                                                                          && (r.Deleted == 0 || r.Deleted == null)
                                                                          && dbContext.UserRegistry.Any(u =>
                                                                              u.RoleRegistryGuid == r.Guid &&
                                                                              u.Name == userName))))
                    select (int?)m.Id)
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (modelId is null)
            {
                return null;
            }

            var encrypted = await dbContext.EntityAnalysisModelInlineFunction
                .Where(f => f.EntityAnalysisModelId == modelId && f.EncryptionId > 0
                                                               && (f.Deleted == 0 || f.Deleted == null))
                .Select(f => f.Guid)
                .ToListAsync(token).ConfigureAwait(false);

            return new CaseWorkflowPreviewModel(modelId.Value, [.. encrypted]);
        }
    }
}