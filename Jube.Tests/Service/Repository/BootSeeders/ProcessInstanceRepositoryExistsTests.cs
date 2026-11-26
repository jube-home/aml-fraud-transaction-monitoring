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
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Preservation;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Repository.BootSeeders
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessInstanceRepositoryExistsTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task ExistsByDefinitionKeyBusinessKeyHeldByEngineAsyncCountsOnlyAnInstanceTheEngineHoldsAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenant = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}InstExists{Guid.NewGuid():N}"[..40],
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            try
            {
                var definitions = new ProcessDefinitionRepository(dbContext, tenant, DatabaseFixture.Prefix);
                var definition = await definitions.InsertAsync(new Data.Poco.ProcessDefinition
                    { DefinitionKey = ProcessPreservationSeed.ReviewKey, KindId = 1, Name = "Review" });

                var version = await new ProcessDefinitionVersionRepository(dbContext, DatabaseFixture.Prefix)
                    .InsertAsync(ProcessPreservationSeed.Version(definition.Id, 1,
                        ProcessDefinitionVersionStatus.Approved, ProcessPreservationSeed.Review("Exists."),
                        DatabaseFixture.Prefix));

                var repository = new ProcessInstanceRepository(dbContext, tenant);

                await InsertAsync(repository, version.Id, "zz-fresh", null, 1);
                await InsertAsync(repository, version.Id, "zz-ended-never-held", null, 4);
                await InsertAsync(repository, version.Id, "zz-ended-held", "engine-1", 4);
                await InsertAsync(repository, version.Id, "zz-running-held", "engine-2", 1);

                (await repository.ExistsByDefinitionKeyBusinessKeyHeldByEngineAsync(
                    ProcessPreservationSeed.ReviewKey, "zz-fresh")).Should().BeFalse();
                (await repository.ExistsByDefinitionKeyBusinessKeyHeldByEngineAsync(
                    ProcessPreservationSeed.ReviewKey, "zz-ended-held")).Should().BeTrue();
                (await repository.ExistsByDefinitionKeyBusinessKeyHeldByEngineAsync(
                    ProcessPreservationSeed.ReviewKey, "zz-running-held")).Should().BeTrue();
                (await repository.ExistsByDefinitionKeyBusinessKeyHeldByEngineAsync(
                    ProcessPreservationSeed.ReviewKey, "zz-ended-never-held")).Should().BeFalse();
                (await repository.ExistsByDefinitionKeyBusinessKeyHeldByEngineAsync(
                    ProcessPreservationSeed.ReviewKey, "zz-absent")).Should().BeFalse();
                (await repository.ExistsByDefinitionKeyBusinessKeyHeldByEngineAsync(
                    "zz-other-definition", "zz-fresh")).Should().BeFalse();
                (await new ProcessInstanceRepository(dbContext, tenant + 1000000)
                    .ExistsByDefinitionKeyBusinessKeyHeldByEngineAsync(ProcessPreservationSeed.ReviewKey,
                        "zz-fresh")).Should().BeFalse();
            }
            finally
            {
                await dbContext.ProcessInstance.Where(w => w.TenantRegistryId == tenant).DeleteAsync();

                var definitionIds = await dbContext.ProcessDefinition.Where(w => w.TenantRegistryId == tenant)
                    .Select(s => s.Id).ToListAsync();

                await dbContext.ProcessDefinitionVersion.Where(w => definitionIds.Contains(w.ProcessDefinitionId))
                    .DeleteAsync();
                await dbContext.ProcessDefinition.Where(w => w.TenantRegistryId == tenant).DeleteAsync();
            }
        }

        private static async Task InsertAsync(ProcessInstanceRepository repository, int versionId, string businessKey,
            string? engineInstanceId, short state)
        {
            var inserted = await repository.TryInsertAsync(new Data.Poco.ProcessInstance
            {
                DefinitionKey = ProcessPreservationSeed.ReviewKey,
                DefinitionVersionId = versionId,
                BusinessKey = businessKey,
                DedupKey = $"zz:{businessKey}",
                EngineInstanceId = engineInstanceId,
                StartedUser = DatabaseFixture.Prefix
            });

            inserted.Should().NotBeNull();

            if (state != 1)
            {
                await repository.MarkEndedAsync(inserted.Id, state, DatabaseFixture.Prefix, "ZzTest");
            }
        }
    }
}
