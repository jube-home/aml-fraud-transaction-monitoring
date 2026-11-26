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

using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query.GetProcessBindingEntityNameQuery;
using Jube.Data.Repository;
using Jube.Process.Abstractions.Models;
using Jube.Test.CaseRisk;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class GetProcessBindingEntityNameQueryTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly CaseRiskSeeder seeder = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await seeder.CleanAsync(dbContext);
        }

        [Fact]
        public async Task AStatusWhoseNamesWereImportedAsNullStillResolvesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var workflow = await seeder.SeedWorkflowAsync(dbContext);
            var tenant = (await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, fx.Seed.UserWithPermission))!
                .Value;

            await dbContext.CaseWorkflow.Where(w => w.Guid == workflow.WorkflowGuid).Set(s => s.Name, (string?)null)
                .UpdateAsync();
            await dbContext.CaseWorkflowStatus.Where(w => w.Guid == workflow.Confirmed).Set(s => s.Name, (string?)null)
                .UpdateAsync();

            var query = new GetProcessBindingEntityNameQuery(dbContext, tenant);

            (await query.ExecuteAsync(ProcessBindingEntityKind.Status, workflow.Confirmed)).Should().NotBeNull(
                "the status exists, so the lookup must not answer as if it were missing");
            (await query.ExecuteAsync(ProcessBindingEntityKind.Workflow, workflow.WorkflowGuid)).Should().NotBeNull();
        }
    }
}
