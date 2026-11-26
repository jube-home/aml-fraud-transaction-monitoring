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
    public sealed class ProcessHookRepositoryExistsTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task ExistsByScopeIdEventKindIdModeIdDefinitionKeyAsyncMatchesOnlyTheSameTenantAndEveryPredicateAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenant = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}HookExists{Guid.NewGuid():N}"[..40],
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            var other = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}HookOther{Guid.NewGuid():N}"[..40],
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
                var repository = new ProcessHookRepository(dbContext, tenant, DatabaseFixture.Prefix);

                var inserted = await repository.InsertAsync(new Data.Poco.ProcessHook
                {
                    Name = "ZzTest hook",
                    EventKindId = 3,
                    ScopeId = 4242,
                    ModeId = 1,
                    DefinitionKey = "zz-test-hook",
                    ReEntrant = false,
                    Enabled = true,
                    DedupePerBusinessKey = true,
                    MaxStartsPerMinute = 60,
                    MaxConcurrentInstances = 100,
                    CompletionPolicyId = 1
                });

                (await repository.ExistsByScopeIdEventKindIdModeIdDefinitionKeyAsync(4242, 3, 1, "zz-test-hook"))
                    .Should().BeTrue();
                (await repository.ExistsByScopeIdEventKindIdModeIdDefinitionKeyAsync(4243, 3, 1, "zz-test-hook"))
                    .Should().BeFalse();
                (await repository.ExistsByScopeIdEventKindIdModeIdDefinitionKeyAsync(4242, 4, 1, "zz-test-hook"))
                    .Should().BeFalse();
                (await repository.ExistsByScopeIdEventKindIdModeIdDefinitionKeyAsync(4242, 3, 2, "zz-test-hook"))
                    .Should().BeFalse();
                (await repository.ExistsByScopeIdEventKindIdModeIdDefinitionKeyAsync(4242, 3, 1, "zz-test-other"))
                    .Should().BeFalse();
                (await new ProcessHookRepository(dbContext, other, DatabaseFixture.Prefix)
                    .ExistsByScopeIdEventKindIdModeIdDefinitionKeyAsync(4242, 3, 1, "zz-test-hook"))
                    .Should().BeFalse();

                await dbContext.ProcessHook.Where(w => w.Id == inserted.Id)
                    .Set(s => s.Deleted, (byte)1).UpdateAsync();

                (await repository.ExistsByScopeIdEventKindIdModeIdDefinitionKeyAsync(4242, 3, 1, "zz-test-hook"))
                    .Should().BeFalse("a deleted hook is not one the installer has to recognise");
            }
            finally
            {
                await dbContext.ProcessHook.Where(w => w.TenantRegistryId == tenant || w.TenantRegistryId == other)
                    .DeleteAsync();
            }
        }
    }
}
