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

namespace Jube.Data.Helpers
{
    using System.Linq;
    using Jube.Data.Context;
    using Jube.Data.Poco;

    public static class CaseRoleVisibility
    {
        extension(IQueryable<Case> cases)
        {
            public IQueryable<Case> VisibleInLiveWorkflowTo(DbContext dbContext,
                string userName)
            {
                return cases.Where(c => dbContext.CaseWorkflow.Any(w => w.Guid == c.CaseWorkflowGuid
                                                                        && (w.Deleted == 0 || w.Deleted == null)))
                    .VisibleTo(dbContext, userName);
            }

            public IQueryable<Case> VisibleTo(DbContext dbContext, string userName)
            {
                return cases.Where(c =>
                    dbContext.CaseWorkflowStatus.Any(s => s.Guid == c.CaseWorkflowStatusGuid
                                                          && (s.Deleted == 0 || s.Deleted == null))
                    && dbContext.CaseWorkflowRole
                        .Where(r => r.CaseWorkflowGuid == c.CaseWorkflowGuid && (r.Deleted == 0 || r.Deleted == null))
                        .Any(r => dbContext.RoleRegistry
                            .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                            .Any(rr => dbContext.UserRegistry
                                .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                    && dbContext.CaseWorkflowStatusRole
                        .Where(r => r.CaseWorkflowStatusGuid == c.CaseWorkflowStatusGuid
                                    && (r.Deleted == 0 || r.Deleted == null))
                        .Any(r => dbContext.RoleRegistry
                            .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                            .Any(rr => dbContext.UserRegistry
                                .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))));
            }
        }
    }
}