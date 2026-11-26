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

namespace Jube.Data.Query.GetProcessBindingEntityNameQuery
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Jube.Process.Abstractions.Models;
    using LinqToDB;
    using LinqToDB.Async;

    public class GetProcessBindingEntityNameQuery(DbContext dbContext, int tenantRegistryId)
    {
        public Task<string> ExecuteAsync(ProcessBindingEntityKind kind, Guid guid, CancellationToken token = default)
        {
            switch (kind)
            {
                case ProcessBindingEntityKind.Form:
                    return (from f in dbContext.CaseWorkflowForm
                            join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                            from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                .DefaultIfEmpty()
                            where f.Guid == guid && (f.Deleted == 0 || f.Deleted == null)
                                                 && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                            orderby f.Id descending
                            select (w.Name ?? "") + " / " + (f.Name ?? "")).FirstOrDefaultAsync(token);
                case ProcessBindingEntityKind.Macro:
                    return (from f in dbContext.CaseWorkflowMacro
                            join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                            from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                .DefaultIfEmpty()
                            where f.Guid == guid && (f.Deleted == 0 || f.Deleted == null)
                                                 && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                            orderby f.Id descending
                            select (w.Name ?? "") + " / " + (f.Name ?? "")).FirstOrDefaultAsync(token);
                case ProcessBindingEntityKind.Model:
                    return (from m in dbContext.EntityAnalysisModel
                            where m.Guid == guid && (m.Deleted == 0 || m.Deleted == null)
                                                 && m.TenantRegistryId == tenantRegistryId
                            orderby m.Id descending
                            select m.Name ?? "").FirstOrDefaultAsync(token);
                case ProcessBindingEntityKind.Action:
                    return (from f in dbContext.CaseWorkflowAction
                            join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                            from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                .DefaultIfEmpty()
                            where f.Guid == guid && (f.Deleted == 0 || f.Deleted == null)
                                                 && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                            orderby f.Id descending
                            select (w.Name ?? "") + " / " + (f.Name ?? "")).FirstOrDefaultAsync(token);
                case ProcessBindingEntityKind.Workflow:
                    return (from w in dbContext.CaseWorkflow
                            from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                .DefaultIfEmpty()
                            where w.Guid == guid && (w.Deleted == 0 || w.Deleted == null)
                                                 && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                            orderby w.Id descending
                            select w.Name ?? "").FirstOrDefaultAsync(token);
                default:
                    return (from f in dbContext.CaseWorkflowStatus
                            join w in dbContext.CaseWorkflow on f.CaseWorkflowId equals w.Id
                            from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                .DefaultIfEmpty()
                            where f.Guid == guid && (f.Deleted == 0 || f.Deleted == null)
                                                 && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                            orderby f.Id descending
                            select (w.Name ?? "") + " / " + (f.Name ?? "")).FirstOrDefaultAsync(token);
            }
        }
    }
}
