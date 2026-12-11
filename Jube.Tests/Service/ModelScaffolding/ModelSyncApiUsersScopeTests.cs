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

using System.Collections.Concurrent;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;
using EngineContext = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Context;
using EngineModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Service.ModelScaffolding
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelSyncApiUsersScopeTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task OnlyTheModelsOfTheTenantBeingVisitedAreRebuiltAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenantModel = new EngineModel { Instance = { TenantRegistryId = 101 } };
            var otherTenantModel = new EngineModel { Instance = { TenantRegistryId = 202 } };

            var context = new EngineContext
            {
                Services =
                {
                    DbContext = dbContext,
                    Log = TestLog.NoOp
                },
                EntityAnalysisModels =
                {
                    ActiveEntityAnalysisModels = new ConcurrentDictionary<int, EngineModel>
                    {
                        [-101] = tenantModel,
                        [-202] = otherTenantModel
                    }
                }
            };

            await context.SyncEntityAnalysisModelApiUsersAsync(101);

            context.Snapshots.PendingEntityAnalysisModelIds.Should().Equal(-101);
        }
    }
}
