/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Query.GetModelIntegrityInputsQuery;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Repository
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EngineNodeRetirementTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly string stopped = $"{DatabaseFixture.Prefix}Stopped{Guid.NewGuid():N}";
        private readonly string running = $"{DatabaseFixture.Prefix}Running{Guid.NewGuid():N}";
        private int tenantRegistryId;

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            tenantRegistryId = await dbContext.UserInTenant.Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(s => s.TenantRegistryId).FirstAsync();

            foreach (var instance in new[] { stopped, running })
            {
                await dbContext.InsertAsync(new EntityAnalysisModelSynchronisationNodeStatusEntry
                {
                    Instance = instance, HeartbeatDate = DateTime.UtcNow, SynchronisedDate = DateTime.UtcNow,
                    TenantRegistryId = tenantRegistryId
                });
            }
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.EntityAnalysisModelSynchronisationNodeStatusEntry
                .Where(w => w.Instance == stopped || w.Instance == running).DeleteAsync();
        }

        [Fact]
        public async Task ANodeThatStopsCleanlyRetiresItsOwnHeartbeatAndNoOneElsesAsync()
        {
            await EngineNodeRetirement.RetireAsync(fx.ConnectionString, TestLog.NoOp, stopped);

            await using var dbContext = fx.GetDbContext();
            var rows = await dbContext.EntityAnalysisModelSynchronisationNodeStatusEntry
                .Where(w => w.Instance == stopped || w.Instance == running).ToListAsync();

            rows.Single(r => r.Instance == stopped).Deleted.Should().Be(1);
            rows.Single(r => r.Instance == stopped).DeletedUser.Should().Be(stopped);
            rows.Single(r => r.Instance == stopped).DeletedDate.Should().NotBeNull();
            rows.Single(r => r.Instance == running).Deleted.Should().Be(0);
        }

        [Fact]
        public async Task ARetiredNodeIsNoLongerOfferedToTheModelIntegrityCheckAsync()
        {
            await EngineNodeRetirement.RetireAsync(fx.ConnectionString, TestLog.NoOp, stopped);

            await using var dbContext = fx.GetDbContext();
            var inputs = await new GetModelIntegrityInputsQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(0);

            inputs.Nodes.Should().NotContain(n => n.Instance == stopped);
            inputs.Nodes.Should().Contain(n => n.Instance == running);
        }

        [Fact]
        public async Task ANodeThatStartsAgainRevivesItsRetiredHeartbeatAsync()
        {
            await EngineNodeRetirement.RetireAsync(fx.ConnectionString, TestLog.NoOp, stopped);

            await using var dbContext = fx.GetDbContext();
            await new Jube.Data.Repository.EntityAnalysisModelSynchronisationNodeStatusEntryRepository(dbContext)
                .UpsertHeartbeatAsync(new EntityAnalysisModelSynchronisationNodeStatusEntry
                {
                    Instance = stopped, TenantRegistryId = tenantRegistryId
                });

            (await dbContext.EntityAnalysisModelSynchronisationNodeStatusEntry
                    .Where(w => w.Instance == stopped).SingleAsync()).Deleted.Should().Be(0);
        }
    }
}
