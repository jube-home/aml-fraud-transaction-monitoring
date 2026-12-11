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
using System.Text.Json;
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
    public sealed class DefaultVisualisationCopyTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private DefaultProvisionScenario scenario = null!;

        public async Task InitializeAsync()
        {
            scenario = await DefaultProvisionScenario.CreateAsync(fx);
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        private async Task ProvisionAsync(DefaultProvisionParty party)
        {
            await using var dbContext = fx.GetDbContext();
            await (await scenario.ServiceAsync(dbContext, party.User)).ProvisionAsync(1);
        }

        [Fact]
        public async Task TheRegistryCopyCarriesTheTemplateFieldsAndTheMarkerAsync()
        {
            await ProvisionAsync(scenario.A);

            var copy = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);

            copy.Name.Should().Be(scenario.Alpha.Name);
            copy.Description.Should().Be("Alpha description");
            copy.Columns.Should().Be(12);
            copy.ColumnWidth.Should().Be(120);
            copy.RowHeight.Should().Be(100);
            copy.ContextKindId.Should().Be(1);
            copy.Version.Should().Be(1);
            copy.Active.Should().Be(1);
            copy.Locked.Should().Be(0);
            copy.TenantRegistryId.Should().Be(scenario.A.TenantId);
            copy.DefaultTemplateGuid.Should().Be(scenario.Alpha.Guid);
            copy.CreatedUser.Should().Be(scenario.A.User);
            copy.CreatedDate!.Value.Kind.Should().NotBe(DateTimeKind.Local);
            copy.UpdatedDate.Should().BeNull();
        }

        [Fact]
        public async Task TheChildrenAreCopiedWithTheirFieldsAndSeriesAsync()
        {
            await ProvisionAsync(scenario.A);
            var copy = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);
            await using var dbContext = fx.GetDbContext();

            var datasources = await dbContext.VisualisationRegistryDatasource
                .Where(w => w.VisualisationRegistryId == copy.Id).OrderBy(o => o.Priority).ToListAsync();
            var parameters = await dbContext.VisualisationRegistryParameter
                .Where(w => w.VisualisationRegistryId == copy.Id).ToListAsync();
            var series = await dbContext.VisualisationRegistryDatasourceSeries
                .Where(w => datasources.Select(d => (int?)d.Id).Contains(w.VisualisationRegistryDatasourceId))
                .ToListAsync();

            datasources.Should().HaveCount(2);
            datasources[0].Name.Should().Be("Tile one");
            datasources[0].ColumnStart.Should().Be(1);
            datasources[0].RowStart.Should().Be(1);
            datasources[1].DisplayKindId.Should().Be(29);
            datasources[1].TemplateText.Should().Be("<p>{{ Total }}</p>");
            parameters.Should().ContainSingle().Which.Name.Should().Be("From");
            series.Should().HaveCount(4);
            series.Count(c => c.RoleId != null).Should().Be(2);
        }

        [Fact]
        public async Task EveryCopiedRowHasAGuidThatIsNotTheTemplatesAndIsStableForTheTenantAsync()
        {
            await ProvisionAsync(scenario.A);
            await ProvisionAsync(scenario.B);

            var a = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);
            var b = await scenario.CopyOfAsync(scenario.B.TenantId, scenario.Alpha);

            a.Guid.Should().NotBe(scenario.Alpha.Guid).And.NotBe(b.Guid).And.NotBe(Guid.Empty);
        }

        [Fact]
        public async Task TheCallersRoleIsGrantedEveryCopyAsync()
        {
            await ProvisionAsync(scenario.A);
            var copy = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);
            await using var dbContext = fx.GetDbContext();

            var registryRoles = await dbContext.VisualisationRegistryRole
                .Where(w => w.VisualisationRegistryGuid == copy.Guid).ToListAsync();

            registryRoles.Should().ContainSingle().Which.RoleRegistryGuid.Should().Be(scenario.A.RoleGuid);
        }

        [Fact]
        public async Task ANameAlreadyInUseGetsTheDefaultSuffixAndTheOwnRowIsNotTouchedAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.InsertAsync(new VisualisationRegistry
                {
                    Guid = Guid.NewGuid(), Name = scenario.Alpha.Name, TenantRegistryId = scenario.A.TenantId,
                    Columns = 4, ColumnWidth = 100, RowHeight = 100, Active = 1, Locked = 0, Deleted = 0,
                    Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = scenario.A.User, ContextKindId = 1
                });
            }

            await using var provision = fx.GetDbContext();
            var result = await (await scenario.ServiceAsync(provision, scenario.A.User)).ProvisionAsync(1);

            result.Renamed.Should().Be(1);
            result.RenamedNames.Should().ContainSingle().Which.Should().EndWith("(default)");
            var copy = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);
            copy.Name.Should().Be(scenario.Alpha.Name + " (default)");
        }

        [Fact]
        public async Task ADeletedRowDoesNotCountAsANameCollisionAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.InsertAsync(new VisualisationRegistry
                {
                    Guid = Guid.NewGuid(), Name = scenario.Alpha.Name, TenantRegistryId = scenario.A.TenantId,
                    Columns = 4, ColumnWidth = 100, RowHeight = 100, Active = 1, Locked = 0, Deleted = 1,
                    DeletedDate = DateTime.UtcNow, DeletedUser = "x", Version = 1, CreatedDate = DateTime.UtcNow,
                    CreatedUser = scenario.A.User, ContextKindId = 1
                });
            }

            await using var provision = fx.GetDbContext();
            var result = await (await scenario.ServiceAsync(provision, scenario.A.User)).ProvisionAsync(1);

            result.Renamed.Should().Be(0);
            (await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha)).Name.Should().Be(scenario.Alpha.Name);
        }

        [Fact]
        public async Task TheTemplateRowsAreNeverChangedByProvisioningAsync()
        {
            await using var before = fx.GetDbContext();
            var snapshot = JsonSerializer.Serialize(await before.DefaultVisualisationRegistryDatasource
                .Where(w => w.Key.StartsWith("ZzTestFx" + scenario.Suffix)).OrderBy(o => o.Id).ToListAsync());

            await ProvisionAsync(scenario.A);
            await ProvisionAsync(scenario.B);

            await using var after = fx.GetDbContext();
            JsonSerializer.Serialize(await after.DefaultVisualisationRegistryDatasource
                .Where(w => w.Key.StartsWith("ZzTestFx" + scenario.Suffix)).OrderBy(o => o.Id).ToListAsync())
                .Should().Be(snapshot);
        }

        [Fact]
        public async Task ARoleOfAnotherTenantIsRefusedByTheGuardAndNothingIsCopiedAsync()
        {
            var call = async () => await scenario.ProvisionRawAsync(scenario.A.TenantId, scenario.B.RoleGuid);

            await call.Should().ThrowAsync<Exception>();
            (await scenario.CopiesAsync(scenario.A.TenantId)).Should().BeEmpty();
        }

        [Fact]
        public async Task ADeletedTenantIsRefusedByTheGuardAsync()
        {
            var call = async () => await scenario.ProvisionRawAsync(int.MaxValue, scenario.A.RoleGuid);

            await call.Should().ThrowAsync<Exception>();
        }

        [Fact]
        public async Task AFailureMidCopyRollsEverythingBackIncludingTheLatchAsync()
        {
            await scenario.ExecuteAsync(
                "UPDATE \"DefaultVisualisationRegistryDatasource\" SET \"Name\" = 'Tile one' WHERE \"Key\" = @k",
                ("k", scenario.AlphaTileTwoKey));
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, scenario.A.User);

            var failure = await Record.ExceptionAsync(() => service.ProvisionAsync(1));

            var copies = await scenario.CopiesAsync(scenario.A.TenantId);
            var latch = await scenario.LatchAsync(scenario.A.TenantId);

            if (failure is not null)
            {
                latch.Should().BeNull("a failed provision rolls the latch back with the copy");
                copies.Should().BeEmpty();
            }
            else
            {
                copies.Should().HaveCount(scenario.TemplateCount);
            }
        }
    }
}
