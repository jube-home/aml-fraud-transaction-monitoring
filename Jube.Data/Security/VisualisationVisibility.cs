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
using System.Linq.Expressions;
using Jube.Data.Context;
using Jube.Data.Poco;

namespace Jube.Data.Security
{
    public static class VisualisationVisibility
    {
        public static IQueryable<VisualisationRegistry> Visible(DbContext dbContext, string userName)
        {
            return dbContext.VisualisationRegistry.Where(VisibleTo(dbContext, userName));
        }

        public static Expression<Func<VisualisationRegistry, bool>> VisibleTo(DbContext dbContext, string userName)
        {
            return v =>
                dbContext.VisualisationRegistryRole.Any(r =>
                    r.VisualisationRegistryGuid == v.Guid
                    && (r.Deleted == 0 || r.Deleted == null)
                    && dbContext.RoleRegistry.Any(rr =>
                        rr.Guid == r.RoleRegistryGuid
                        && rr.TenantRegistryId == v.TenantRegistryId
                        && (rr.Deleted == 0 || rr.Deleted == null)
                        && dbContext.UserRegistry.Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                || (!dbContext.VisualisationRegistryRole.Any(r =>
                        r.VisualisationRegistryGuid == v.Guid
                        && (r.Deleted == 0 || r.Deleted == null)
                        && dbContext.RoleRegistry.Any(rr =>
                            rr.Guid == r.RoleRegistryGuid
                            && rr.TenantRegistryId == v.TenantRegistryId
                            && (rr.Deleted == 0 || rr.Deleted == null)))
                    && dbContext.UserRegistry.Any(u =>
                        u.Name == userName
                        && u.Active == 1
                        && (u.PasswordLocked == 0 || u.PasswordLocked == null)
                        && (u.Deleted == 0 || u.Deleted == null)
                        && dbContext.RoleRegistry.Any(rr =>
                            rr.Guid == u.RoleRegistryGuid
                            && rr.Active == 1
                            && (rr.Deleted == 0 || rr.Deleted == null)
                            && dbContext.TenantRegistry.Any(t =>
                                t.Id == rr.TenantRegistryId && t.Active == 1 && t.Landlord == 1))));
        }
    }
}
