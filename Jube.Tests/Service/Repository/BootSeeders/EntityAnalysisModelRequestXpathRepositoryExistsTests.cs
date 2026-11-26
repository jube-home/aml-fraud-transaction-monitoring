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
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Repository.BootSeeders
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EntityAnalysisModelRequestXpathRepositoryExistsTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task ExistsByEntityAnalysisModelIdNameIncludingDeletedAsyncSeesLiveAndDeletedRowsOfThatModelOnlyAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenant = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}XpathExists{Guid.NewGuid():N}"[..40],
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            var model = await InsertModelAsync(dbContext, tenant);
            var otherModel = await InsertModelAsync(dbContext, tenant);

            try
            {
                var live = await InsertXpathAsync(dbContext, model, "ZzTestLive", 0);
                await InsertXpathAsync(dbContext, model, "ZzTestDeleted", 1);

                var repository = new EntityAnalysisModelRequestXpathRepository(dbContext, tenant);

                (await repository.ExistsByEntityAnalysisModelIdNameIncludingDeletedAsync(model, "ZzTestLive"))
                    .Should().BeTrue();
                (await repository.ExistsByEntityAnalysisModelIdNameIncludingDeletedAsync(model, "ZzTestDeleted"))
                    .Should().BeTrue("a field the owner deleted must not be seeded again");
                (await repository.ExistsByEntityAnalysisModelIdNameIncludingDeletedAsync(model, "ZzTestAbsent"))
                    .Should().BeFalse();
                (await repository.ExistsByEntityAnalysisModelIdNameIncludingDeletedAsync(otherModel, "ZzTestLive"))
                    .Should().BeFalse();

                live.Should().BeGreaterThan(0);
            }
            finally
            {
                await dbContext.EntityAnalysisModelRequestXpath
                    .Where(w => w.EntityAnalysisModelId == model || w.EntityAnalysisModelId == otherModel)
                    .DeleteAsync();
                await dbContext.EntityAnalysisModel.Where(w => w.Id == model || w.Id == otherModel).DeleteAsync();
            }
        }

        private static Task<int> InsertModelAsync(Jube.Data.Context.DbContext dbContext, int tenant)
        {
            return dbContext.InsertWithInt32IdentityAsync(new Data.Poco.EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}XpathModel{Guid.NewGuid():N}"[..40],
                Guid = Guid.NewGuid(),
                TenantRegistryId = tenant,
                Active = 1,
                Locked = 0,
                Deleted = 0
            });
        }

        private static Task<int> InsertXpathAsync(Jube.Data.Context.DbContext dbContext, int model, string name,
            byte deleted)
        {
            return dbContext.InsertWithInt32IdentityAsync(new Data.Poco.EntityAnalysisModelRequestXpath
            {
                EntityAnalysisModelId = model,
                Name = name,
                DataTypeId = 1,
                XPath = "$.zzTest",
                Active = 1,
                Locked = 0,
                Version = 1,
                CreatedUser = DatabaseFixture.Prefix,
                CreatedDate = DateTime.UtcNow,
                Deleted = deleted
            });
        }
    }
}
