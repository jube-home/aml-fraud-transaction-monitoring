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
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query;
using Jube.Service.EntityApproval;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Test.Audit.Platform.Support
{
    public static class ApprovalSeed
    {
        public static async Task<int> TenantOfAsync(DatabaseFixture fixture, string user)
        {
            await using var db = fixture.GetDbContext();

            return (await db.UserInTenant.FirstAsync(f => f.User == user)).TenantRegistryId;
        }

        public static async Task<int> RequestXPathAsync(DatabaseFixture fixture, string createdBy, int tenantId,
            int version = 1)
        {
            await using var db = fixture.GetDbContext();

            var modelId = await db.InsertWithInt32IdentityAsync(new EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}AudAppr{Guid.NewGuid():N}"[..40], Guid = Guid.NewGuid(),
                TenantRegistryId = tenantId, Active = 1, Locked = 0, Deleted = 0, Version = 1,
                CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });

            var name = $"ZzAudAp{Guid.NewGuid():N}"[..20];

            return await db.InsertWithInt32IdentityAsync(new EntityAnalysisModelRequestXpath
            {
                EntityAnalysisModelId = modelId, Name = name, XPath = $"$.{name}", Guid = Guid.NewGuid(), Active = 1,
                Locked = 0, Deleted = 0, Version = version, CreatedDate = DateTime.UtcNow, CreatedUser = createdBy
            });
        }

        public static Task<EntityApprovalService> ServiceAsync(DbContext db, string user, int required = 1)
        {
            var requirements = required == 1
                ? ApprovalRequirements.Defaults
                : ApprovalRequirements.FromSettings(k => k == ApprovalRequirements.Setting
                    ? required.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : null);

            return EntityApprovalService.CreateAsync(db, user, TestLog.NoOp, requirements,
                new Jube.Service.Reactivity.NullServiceChangeBus());
        }

        public static async Task<int> LiveRowsAsync(DatabaseFixture fixture, int entityId)
        {
            await using var db = fixture.GetDbContext();

            return await db.EntityApproval.CountAsync(w => w.EntityId == entityId
                                                            && w.EntityApprovalKindId == 6
                                                            && (w.Deleted == 0 || w.Deleted == null));
        }
    }
}
