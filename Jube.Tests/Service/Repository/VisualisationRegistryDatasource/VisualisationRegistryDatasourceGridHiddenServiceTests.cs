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
using Jube.Dto.Options;
using Jube.Dto.Repository.VisualisationRegistryDatasource;
using Jube.Service.Exceptions.Repository.VisualisationRegistryDatasource;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Repository.VisualisationRegistryDatasource
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class VisualisationRegistryDatasourceGridHiddenServiceTests(DatabaseFixture fx)
        : VisualisationRegistryDatasourceServiceTestBase(fx)
    {
        private const string FourColumns =
            "SELECT 'a' AS \"Day\", 1.5 AS \"Alpha\", 7 AS \"Beta\", 'n' AS \"Notes\"";

        private static VisualisationRegistryDatasourceDto NewDatasource(int registryId, params string[] hidden)
        {
            return new VisualisationRegistryDatasourceDto
            {
                VisualisationRegistryId = registryId,
                Name = $"{DatabaseFixture.Prefix}Hide{Guid.NewGuid():N}"[..40],
                Active = true,
                Command = FourColumns,
                Priority = 1,
                RowSpan = 1,
                ColumnSpan = 1,
                IncludeGrid = true,
                GridHidden = [.. hidden]
            };
        }

        [Fact]
        public async Task HiddenColumnsAreStoredOnTheSeriesRowsAndReadBackInSelectOrderAsync()
        {
            var (dbContext, service, registryId) = await ArrangeAsync("HideStore");

            var saved = await service.InsertAsync(NewDatasource(registryId, "Notes", "Alpha"));
            createdDatasourceIds.Add(saved.Id);

            var series = await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasourceSeries>()
                .Where(s => s.VisualisationRegistryDatasourceId == saved.Id && s.Deleted == 0)
                .OrderBy(s => s.Ordinal).ToListAsync();

            series.Select(s => s.Name).Should().Equal("Day", "Alpha", "Beta", "Notes");
            series.Select(s => s.GridHidden).Should().Equal(null, 1, null, 1);

            (await service.GetByIdAsync(saved.Id))!.GridHidden.Should().Equal("Alpha", "Notes");
            (await service.GetByGuidAsync(saved.Guid))!.GridHidden.Should().Equal("Alpha", "Notes");
        }

        [Fact]
        public async Task AnUpdateReplacesTheHiddenColumnsAndAnEmptyListShowsThemAllAsync()
        {
            var (_, service, registryId) = await ArrangeAsync("HideUpdate");

            var saved = await service.InsertAsync(NewDatasource(registryId, "Alpha"));
            createdDatasourceIds.Add(saved.Id);

            var update = NewDatasource(registryId, "Beta");
            update.Id = saved.Id;
            update.Name = saved.Name;
            update.Version = saved.Version;

            var updated = await service.UpdateAsync(update);

            (await service.GetByIdAsync(saved.Id))!.GridHidden.Should().Equal("Beta");

            var cleared = NewDatasource(registryId);
            cleared.Id = saved.Id;
            cleared.Name = saved.Name;
            cleared.Version = updated.Version;

            await service.UpdateAsync(cleared);

            (await service.GetByIdAsync(saved.Id))!.GridHidden.Should().BeEmpty();
        }

        [Fact]
        public async Task HidingAColumnTheSqlDoesNotReturnIsRefusedWithTheNameAsync()
        {
            var (dbContext, service, registryId) = await ArrangeAsync("HideMissing");

            var act = () => service.InsertAsync(NewDatasource(registryId, "Gamma"));

            var thrown = await act.Should().ThrowAsync<DtoValidationException>();
            thrown.Which.Result.Errors.Should().Contain(e => e.PropertyName == "GridHidden" &&
                                                             e.ErrorCode == "GridHiddenColumnUnknown" &&
                                                             e.ErrorMessage.Contains("Gamma"));

            (await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasource>()
                .CountAsync(d => d.VisualisationRegistryId == registryId)).Should().Be(0);
        }

        [Fact]
        public async Task ANullListFromAClientHidesNothingAsync()
        {
            var (_, service, registryId) = await ArrangeAsync("HideNull");
            var dto = NewDatasource(registryId);
            dto.GridHidden = null!;

            var saved = await service.InsertAsync(dto);
            createdDatasourceIds.Add(saved.Id);

            (await service.GetByIdAsync(saved.Id))!.GridHidden.Should().BeEmpty();
        }

        [Fact]
        public async Task ThePreviewLeavesHiddenColumnsOutOfTheGridInTheOrderOfTheSqlAsync()
        {
            var (_, service, registryId) = await ArrangeAsync("HidePreview");

            var card = await service.PreviewAsync(new VisualisationRegistryDatasourcePreviewRequestDto
            {
                VisualisationRegistryId = registryId,
                Command = FourColumns,
                DisplayKindId = 0,
                IncludeGrid = true,
                GridHidden = ["Notes", "Day", "Gone"]
            });

            card.StateId.Should().Be((int)DatasourceCardState.Ready);
            card.Grid!.Columns.Select(c => c.Name).Should().Equal("Alpha", "Beta");
            card.Grid.Rows[0].Should().HaveCount(2);
        }
    }
}
