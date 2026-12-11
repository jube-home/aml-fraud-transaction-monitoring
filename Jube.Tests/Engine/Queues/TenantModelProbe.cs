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
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;

namespace Jube.Test.Engine.Queues
{
    public static class TenantModelProbe
    {
        public static async Task<(int TenantRegistryId, int ModelId)> SeedAsync(DbContext dbContext)
        {
            var name = $"{DatabaseFixture.Prefix}TagTenant{Guid.NewGuid():N}";
            var tenantRegistryId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = name, Active = 1, Locked = 0, Deleted = 0, Landlord = 0, Version = 1,
                CreatedUser = "queue-test", CreatedDate = DateTime.UtcNow
            });
            var modelId = await dbContext.InsertWithInt32IdentityAsync(new EntityAnalysisModel
            {
                Name = name, Guid = Guid.NewGuid(), Active = 1, Locked = 0, Deleted = 0,
                TenantRegistryId = tenantRegistryId, CreatedUser = "queue-test", CreatedDate = DateTime.UtcNow
            });

            return (tenantRegistryId, modelId);
        }
    }
}
