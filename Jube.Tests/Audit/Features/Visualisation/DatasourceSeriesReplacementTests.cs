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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Exceptions.Repository.VisualisationRegistryDatasource;
using Jube.Test.Audit.Features.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Audit.Features.Visualisation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DatasourceSeriesReplacementTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly VisualisationHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        private static string Name(string label)
        {
            return $"{DatabaseFixture.Prefix}{label}{Guid.NewGuid():N}{Guid.NewGuid():N}"[..40];
        }

        [Fact]
        public async Task UpdatingTheCommandReplacesTheLiveSeriesWithTheNewColumnsInOrderWithMastersTypeNumbersAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, user) = await harness.CreateTenantWithPermissionAsync(dbContext, "Series",
                [VisualisationHarness.DatasourcePermissionSpec]);
            var registryId = await harness.CreateRegistryAsync(dbContext, tenantId, user);
            var service = await harness.BuildServiceAsync(dbContext, user);
            var saved = await service.InsertAsync(VisualisationHarness.NewDto(registryId, Name("S"),
                "select 1 as \"A\", 2::bigint as \"B\""));
            harness.Track(saved.Id);
            saved.Command =
                "select now() as \"C\", 1.5::double precision as \"D\", 1::smallint as \"E\", " +
                "array[1.0::double precision] as \"F\", array['x'] as \"G\", 'x' as \"H\"";

            await service.UpdateAsync(saved);

            var live = await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasourceSeries>()
                .Where(w => w.VisualisationRegistryDatasourceId == saved.Id && w.Deleted == 0)
                .OrderBy(o => o.Ordinal).ToListAsync();
            live.Select(s => s.Name).Should().Equal("C", "D", "E", "F", "G", "H");
            live.Select(s => s.DataTypeId).Should().Equal(4, 3, 5, 6, 7, 1);
        }

        [Fact]
        public async Task ARefusedCommandLeavesTheStoredCommandTheLiveSeriesAndTheHistoryUntouchedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, user) = await harness.CreateTenantWithPermissionAsync(dbContext, "Refused",
                [VisualisationHarness.DatasourcePermissionSpec]);
            var registryId = await harness.CreateRegistryAsync(dbContext, tenantId, user);
            var service = await harness.BuildServiceAsync(dbContext, user);
            const string original = "select 1 as \"A\", 2::bigint as \"B\"";
            var saved = await service.InsertAsync(VisualisationHarness.NewDto(registryId, Name("R"), original));
            harness.Track(saved.Id);
            var versionsBefore = await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasourceVersion>()
                .CountAsync(w => w.VisualisationRegistryDatasourceId == saved.Id);
            saved.Command = "select * from pg_shadow";

            Func<Task> act = async () => await service.UpdateAsync(saved);

            await act.Should().ThrowAsync<SqlValidationFailedException>();
            var stored = await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasource>()
                .FirstAsync(w => w.Id == saved.Id);
            stored.Command.Should().Be(original);
            var live = await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasourceSeries>()
                .Where(w => w.VisualisationRegistryDatasourceId == saved.Id && w.Deleted == 0).ToListAsync();
            live.Select(s => s.Name).Should().BeEquivalentTo("A", "B");
            (await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasourceVersion>()
                .CountAsync(w => w.VisualisationRegistryDatasourceId == saved.Id)).Should().Be(versionsBefore);
        }

        [Theory]
        [InlineData("select * from \"NoSuchTableZz\"", "42P01", "relation")]
        [InlineData("select cast('x' as int)", "22P02", "invalid input syntax")]
        public async Task ACommandTheDatabaseRefusesIsAValidationFailureThatNeverCarriesTheDatabaseTextAsync(
            string command, string sqlState, string databaseWording)
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, user) = await harness.CreateTenantWithPermissionAsync(dbContext, "DbText",
                [VisualisationHarness.DatasourcePermissionSpec]);
            var registryId = await harness.CreateRegistryAsync(dbContext, tenantId, user);
            var service = await harness.BuildServiceAsync(dbContext, user);
            var name = Name("E");

            var act = async () =>
            {
                var saved = await service.InsertAsync(VisualisationHarness.NewDto(registryId, name, command));
                harness.Track(saved.Id);
            };

            var thrown = (await act.Should().ThrowAsync<SqlValidationFailedException>()).Which;
            var text = string.Join(" | ", thrown.Result.Errors.Select(e => e.ErrorMessage));
            text.Should().NotContainEquivalentOf(databaseWording).And.NotContain(sqlState)
                .And.NotContain("Npgsql").And.NotContainEquivalentOf("position");
            (await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasource>().CountAsync(w => w.Name == name))
                .Should().Be(0);
        }
    }
}
