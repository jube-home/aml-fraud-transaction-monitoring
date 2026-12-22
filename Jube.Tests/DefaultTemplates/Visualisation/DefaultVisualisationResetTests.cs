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
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.DefaultTemplates.Visualisation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultVisualisationResetTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private DefaultProvisionScenario scenario = null!;

        public async Task InitializeAsync()
        {
            scenario = await DefaultProvisionScenario.CreateAsync(fx);
            await using var dbContext = fx.GetDbContext();
            await (await scenario.ServiceAsync(dbContext, scenario.A.User)).ProvisionAsync(1);
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        private async Task<Jube.Dto.Repository.DefaultProvision.DefaultProvisionResultDto> ResetAsync()
        {
            await using var dbContext = fx.GetDbContext();

            return await (await scenario.ServiceAsync(dbContext, scenario.A.User)).ResetAsync(1);
        }

        private async Task EditAsync(DefaultProvisionFixtureTemplate template)
        {
            var copy = await scenario.CopyOfAsync(scenario.A.TenantId, template);
            await using var dbContext = fx.GetDbContext();
            await dbContext.VisualisationRegistry.Where(w => w.Id == copy.Id)
                .Set(s => s.Name, copy.Name + " edited").Set(s => s.Version, 2)
                .Set(s => s.UpdatedDate, DateTime.UtcNow).Set(s => s.UpdatedUser, scenario.A.User).UpdateAsync();
        }

        [Fact]
        public async Task APristineCopyIsRetiredAndReplacedUnderANewGuidAsync()
        {
            var before = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);

            var result = await ResetAsync();

            result.Replaced.Should().Be(scenario.TemplateCount);
            result.Kept.Should().Be(0);
            var after = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);
            after.Guid.Should().NotBe(before.Guid);
            after.Name.Should().Be(scenario.Alpha.Name);
            var retired = (await scenario.CopiesAsync(scenario.A.TenantId, true)).Single(s => s.Guid == before.Guid);
            retired.Deleted.Should().Be(1);
        }

        [Fact]
        public async Task AnEditedCopyIsKeptRenamedAndNotMarkedAsADefaultAsync()
        {
            await EditAsync(scenario.Alpha);

            var result = await ResetAsync();

            result.Kept.Should().Be(1);
            result.Replaced.Should().Be(scenario.TemplateCount - 1);
            result.KeptNames.Should().ContainSingle().Which.Should().Contain("(kept ");
            var kept = (await scenario.CopiesAsync(scenario.A.TenantId))
                .Single(s => s.Name.Contains("(kept ", StringComparison.Ordinal));
            kept.DefaultTemplateGuid.Should().BeNull();
            kept.Deleted.Should().NotBe(1);
            (await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha)).Guid.Should().NotBe(kept.Guid);
        }

        [Fact]
        public async Task TheKeptCopyKeepsItsChildrenAndTheEditAuditRowIsWrittenAsync()
        {
            var edited = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);
            await EditAsync(scenario.Alpha);

            await ResetAsync();

            await using var dbContext = fx.GetDbContext();
            (await dbContext.VisualisationRegistryDatasource.CountAsync(c => c.VisualisationRegistryId == edited.Id
                                                                             && (c.Deleted == null || c.Deleted == 0)))
                .Should().Be(2);
            (await dbContext.GetTable<VisualisationRegistryVersion>()
                    .AnyAsync(a => a.VisualisationRegistryId == edited.Id))
                .Should().BeTrue();
        }

        [Fact]
        public async Task ARowWithoutTheMarkerIsNeverTouchedByAResetAsync()
        {
            Guid ownGuid;
            await using (var dbContext = fx.GetDbContext())
            {
                ownGuid = Guid.NewGuid();
                await dbContext.InsertAsync(new VisualisationRegistry
                {
                    Guid = ownGuid, Name = scenario.NamePrefix + " Own", TenantRegistryId = scenario.A.TenantId,
                    Columns = 4, ColumnWidth = 100, RowHeight = 100, Active = 1, Locked = 0, Deleted = 0,
                    Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = scenario.A.User, ContextKindId = 1
                });
            }

            await ResetAsync();

            await using var after = fx.GetDbContext();
            var own = await after.VisualisationRegistry.FirstAsync(f => f.Guid == ownGuid);
            own.Deleted.Should().Be(0);
            own.Name.Should().Be(scenario.NamePrefix + " Own");
        }

        [Fact]
        public async Task AMissingCopyIsRecreatedAndCountedAsCopiedAsync()
        {
            var copy = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Beta);
            await scenario.ExecuteAsync(
                "UPDATE \"VisualisationRegistry\" SET \"Deleted\" = 1, \"DeletedDate\" = now() at time zone 'utc', \"DeletedUser\" = 'x' WHERE \"Id\" = @id",
                ("id", copy.Id));

            var result = await ResetAsync();

            result.Copied.Should().Be(1);
            (await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Beta)).Id.Should().NotBe(copy.Id);
        }

        [Fact]
        public async Task ExtraRoleGrantsOnAPristineCopySurviveTheResetAsync()
        {
            var copy = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.InsertAsync(new VisualisationRegistryRole
                {
                    Guid = Guid.NewGuid(), VisualisationRegistryGuid = copy.Guid,
                    RoleRegistryGuid = await dbContext.UserRegistry
                        .Where(w => w.Name == fx.Seed.UserWithoutPermission).Select(s => s.RoleRegistryGuid)
                        .FirstAsync(),
                    CreatedDate = DateTime.UtcNow, CreatedUser = scenario.A.User, Deleted = 0, Version = 1
                });
            }

            await ResetAsync();

            var fresh = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);
            await using var after = fx.GetDbContext();
            (await after.VisualisationRegistryRole.CountAsync(c => c.VisualisationRegistryGuid == fresh.Guid
                                                                   && (c.Deleted == null || c.Deleted == 0)))
                .Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task AResetIncrementsTheGenerationAndStampsTheLatchAsync()
        {
            await ResetAsync();
            await ResetAsync();

            var latch = await scenario.LatchAsync(scenario.A.TenantId);

            latch!.Generation.Should().Be(2);
            latch.ResetUser.Should().Be(scenario.A.User);
            latch.ResetDate.Should().NotBeNull();
        }

        [Fact]
        public async Task AResetOfOneTenantLeavesAnotherTenantsCopiesAloneAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                await (await scenario.ServiceAsync(dbContext, scenario.B.User)).ProvisionAsync(1);
            }

            var before = await scenario.CopyOfAsync(scenario.B.TenantId, scenario.Alpha);

            await ResetAsync();

            (await scenario.CopyOfAsync(scenario.B.TenantId, scenario.Alpha)).Guid.Should().Be(before.Guid);
        }

        [Fact]
        public async Task TheResetPreviewCountsPristineEditedAndMissingAsync()
        {
            await EditAsync(scenario.Alpha);
            var beta = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Beta);
            await scenario.ExecuteAsync(
                "UPDATE \"VisualisationRegistry\" SET \"Deleted\" = 1, \"DeletedDate\" = now() at time zone 'utc', \"DeletedUser\" = 'x' WHERE \"Id\" = @id",
                ("id", beta.Id));
            await using var dbContext = fx.GetDbContext();

            var state = await (await scenario.ServiceAsync(dbContext, scenario.A.User)).StateAsync(1);

            state.EditedCount.Should().Be(1);
            state.MissingCount.Should().Be(1);
        }

        [Fact]
        public async Task ARegistryUpdateKeepsTheMarkerAsync()
        {
            var copy = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);
            await using var dbContext = fx.GetDbContext();
            var repository = new Jube.Data.Repository.VisualisationRegistryRepository(dbContext,
                scenario.A.TenantId);

            copy.Name += " renamed";
            await repository.UpdateAsync(copy);

            (await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha)).Id.Should().Be(copy.Id);
        }
    }
}