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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Helpers.Exceptions;
using Jube.Dto.Repository.VisualisationRegistryDatasource;
using Jube.Service.Exceptions.Repository.VisualisationRegistryDatasource;
using Jube.Service.Reactivity.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Repository.VisualisationRegistryDatasource
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class VisualisationRegistryDatasourceLayoutServiceTests(DatabaseFixture fx)
        : VisualisationRegistryDatasourceServiceTestBase(fx)
    {
        private async Task<VisualisationRegistryDatasourceDto> InsertTileAsync(
            global::Jube.Service.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceService
                service, int registryId, string label, double priority)
        {
            var created = await service.InsertAsync(new VisualisationRegistryDatasourceDto
            {
                VisualisationRegistryId = registryId,
                Name = $"{DatabaseFixture.Prefix}{label}{Guid.NewGuid():N}",
                Active = true,
                Command = "SELECT 1::integer AS \"ExampleColumn\"",
                Priority = priority,
                RowSpan = 1,
                ColumnSpan = 1,
                IncludeGrid = true
            });

            CreatedDatasourceIds.Add(created.Id);

            return created;
        }

        private static VisualisationRegistryDatasourceLayoutTileDto Tile(VisualisationRegistryDatasourceDto source,
            int column, int row, int columns, int rows, double priority)
        {
            return new VisualisationRegistryDatasourceLayoutTileDto
            {
                Id = source.Id,
                Version = source.Version,
                ColumnStart = column,
                RowStart = row,
                ColumnSpan = columns,
                RowSpan = rows,
                Priority = priority
            };
        }

        [Fact]
        public async Task LayoutPlacesAndSizesEveryTileAndReturnsTheNewVersionsAsync()
        {
            var (dbContext, service, registryId) = await ArrangeAsync("LayoutOk");
            var a = await InsertTileAsync(service, registryId, "A", 1);
            var b = await InsertTileAsync(service, registryId, "B", 2);

            var saved = await service.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
            {
                VisualisationRegistryId = registryId,
                Tiles = [Tile(a, 7, 3, 4, 2, 10), Tile(b, 1, 1, 6, 3, 20)]
            });

            saved.Tiles.Should().HaveCount(2);
            saved.Tiles.Single(s => s.Id == a.Id).Version.Should().Be(2);

            var rows = await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasource>()
                .Where(w => w.Id == a.Id || w.Id == b.Id).ToListAsync();

            rows.Single(s => s.Id == a.Id).Should().Match<Data.Poco.VisualisationRegistryDatasource>(r =>
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                r.ColumnStart == 7 && r.RowStart == 3 && r.ColumnSpan == 4 && r.RowSpan == 2 && r.Priority == 10
                && r.Version == 2 && r.UpdatedUser != null);

            rows.Single(s => s.Id == b.Id).Should().Match<Data.Poco.VisualisationRegistryDatasource>(r =>
                r.ColumnStart == 1 && r.RowStart == 1 && r.ColumnSpan == 6 && r.RowSpan == 3);
        }

        [Fact]
        public async Task LayoutPublishesOneUpdatedEventForTheVisualisationAsync()
        {
            var (dbContext, service, registryId) = await ArrangeAsync("LayoutEvent");
            var a = await InsertTileAsync(service, registryId, "A", 1);
            var userName = (await dbContext.GetTable<Data.Poco.VisualisationRegistry>()
                .Where(w => w.Id == registryId).SingleAsync()).CreatedUser;
            var bus = new Models.CapturingBus();
            var publishing = await BuildServiceAsync(dbContext, userName, bus);

            await publishing.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
            {
                VisualisationRegistryId = registryId,
                Tiles = [Tile(a, 2, 2, 3, 2, 5)]
            });

            bus.Published.Should().ContainSingle();
            bus.Published[0].Kind.Should().Be(ServiceChangeKind.Updated);
            bus.Published[0].EntityId.Should().Be(registryId);
        }

        [Fact]
        public async Task LayoutLeavesTheQueryAndTheNameAloneAndKeepsTheSupersededVersionAsync()
        {
            var (dbContext, service, registryId) = await ArrangeAsync("LayoutKeep");
            var a = await InsertTileAsync(service, registryId, "Keep", 1);

            await service.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
            {
                VisualisationRegistryId = registryId,
                Tiles = [Tile(a, 2, 2, 3, 3, 5)]
            });

            var row = await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasource>()
                .SingleAsync(w => w.Id == a.Id);

            row.Command.Should().Be(a.Command);
            row.Name.Should().Be(a.Name);
            row.DisplayKindId.GetValueOrDefault().Should().Be(a.DisplayKindId);

            var history = await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasourceVersion>()
                .Where(w => w.VisualisationRegistryDatasourceId == a.Id).ToListAsync();

            history.Should().ContainSingle(h => h.Version == 1 && h.ColumnStart == null && h.RowStart == null);
        }

        [Fact]
        public async Task LayoutWithZeroStartsLeavesTheTileUnplacedAsync()
        {
            var (dbContext, service, registryId) = await ArrangeAsync("LayoutZero");
            var a = await InsertTileAsync(service, registryId, "Zero", 1);

            await service.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
            {
                VisualisationRegistryId = registryId,
                Tiles = [Tile(a, 5, 5, 2, 2, 1)]
            });

            var again = (await service.GetByIdAsync(a.Id))!;

            again.ColumnStart.Should().Be(5);

            await service.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
            {
                VisualisationRegistryId = registryId,
                Tiles = [Tile(again, 0, 0, 2, 2, 1)]
            });

            var row = await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasource>()
                .SingleAsync(w => w.Id == a.Id);

            row.ColumnStart.Should().BeNull();
            row.RowStart.Should().BeNull();
        }

        [Fact]
        public async Task LayoutIsRefusedAsAWholeWhenOneTileIsStaleAndNoTileMovesAsync()
        {
            var (dbContext, service, registryId) = await ArrangeAsync("LayoutStale");
            var a = await InsertTileAsync(service, registryId, "StaleA", 1);
            var b = await InsertTileAsync(service, registryId, "StaleB", 2);

            var stale = Tile(b, 9, 9, 2, 2, 2);
            stale.Version = 99;

            await Assert.ThrowsAsync<VersionConflictException>(() =>
                service.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
                {
                    VisualisationRegistryId = registryId,
                    Tiles = [Tile(a, 4, 4, 2, 2, 1), stale]
                }));

            var rows = await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasource>()
                .Where(w => w.Id == a.Id || w.Id == b.Id).ToListAsync();

            rows.Should().OnlyContain(r => r.ColumnStart == null && r.Version == 1);
        }

        [Fact]
        public async Task LayoutRefusesATileFromAnotherDashboardAsync()
        {
            var (dbContext, service, registryId) = await ArrangeAsync("LayoutOther");
            var other = await CreateRegistryAsync(dbContext, (await dbContext
                    .GetTable<Data.Poco.VisualisationRegistry>().SingleAsync(s => s.Id == registryId)).TenantRegistryId
                .GetValueOrDefault(), "layout");
            var a = await InsertTileAsync(service, registryId, "Here", 1);
            var elsewhere = await InsertTileAsync(service, other, "There", 1);

            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
                {
                    VisualisationRegistryId = registryId,
                    Tiles = [Tile(a, 1, 1, 2, 2, 1), Tile(elsewhere, 3, 1, 2, 2, 2)]
                }));

            (await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasource>()
                .Where(w => w.Id == a.Id).Select(s => s.ColumnStart).SingleAsync()).Should().BeNull();
        }

        [Fact]
        public async Task LayoutRefusesALockedTileAsync()
        {
            var (dbContext, service, registryId) = await ArrangeAsync("LayoutLocked");
            var a = await InsertTileAsync(service, registryId, "Locked", 1);

            await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasource>().Where(w => w.Id == a.Id)
                .Set(s => s.Locked, (byte)1).UpdateAsync();

            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
                {
                    VisualisationRegistryId = registryId,
                    Tiles = [Tile(a, 1, 1, 2, 2, 1)]
                }));
        }

        [Fact]
        public async Task LayoutCannotReachAnotherTenantsDashboardAsync()
        {
            var (_, service, registryId) = await ArrangeAsync("LayoutOwner");
            var a = await InsertTileAsync(service, registryId, "Owned", 1);

            var (dbContextB, serviceB, _) = await ArrangeAsync("LayoutIntruder");

            var intruder = await Record.ExceptionAsync(() =>
                serviceB.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
                {
                    VisualisationRegistryId = registryId,
                    Tiles = [Tile(a, 1, 1, 2, 2, 1)]
                }));

            intruder.Should().NotBeNull();
            (await dbContextB.GetTable<Data.Poco.VisualisationRegistryDatasource>()
                .Where(w => w.Id == a.Id).Select(s => s.ColumnStart).SingleAsync()).Should().BeNull();
        }

        [Fact]
        public async Task LayoutNeedsTheDatasourceWritePermissionAsync()
        {
            var dbContext = OpenContext();

            var (tenantId, userName) = await CreateTenantWithPermissionAsync(dbContext, "LayoutRead", [28]);
            var registryId = await CreateRegistryAsync(dbContext, tenantId, userName);
            var service = await BuildServiceAsync(dbContext, userName);

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                service.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
                {
                    VisualisationRegistryId = registryId,
                    Tiles = [new VisualisationRegistryDatasourceLayoutTileDto { Id = 1, ColumnSpan = 1, RowSpan = 1 }]
                }));
        }

        public static IEnumerable<object[]> InvalidLayouts()
        {
            yield return ["LayoutTilesInvalid", new List<VisualisationRegistryDatasourceLayoutTileDto>()];

            yield return
            [
                "LayoutTilesInvalid", Enumerable.Range(1, 201)
                    .Select(i => new VisualisationRegistryDatasourceLayoutTileDto
                        { Id = i, ColumnSpan = 1, RowSpan = 1 })
                    .ToList()
            ];

            yield return
            [
                "LayoutTilesInvalid",
                new List<VisualisationRegistryDatasourceLayoutTileDto>
                {
                    new() { Id = 5, ColumnSpan = 1, RowSpan = 1 }, new() { Id = 5, ColumnSpan = 1, RowSpan = 1 }
                }
            ];

            yield return
            [
                "ColumnStartRange",
                new List<VisualisationRegistryDatasourceLayoutTileDto>
                {
                    new() { Id = 5, ColumnStart = 1001, ColumnSpan = 1, RowSpan = 1 }
                }
            ];

            yield return
            [
                "RowStartRange",
                new List<VisualisationRegistryDatasourceLayoutTileDto>
                {
                    new() { Id = 5, RowStart = -1, ColumnSpan = 1, RowSpan = 1 }
                }
            ];

            yield return
            [
                "ColumnSpanRange",
                new List<VisualisationRegistryDatasourceLayoutTileDto>
                {
                    new() { Id = 5, ColumnSpan = -1, RowSpan = 1 }
                }
            ];

            yield return
            [
                "RowSpanRange",
                new List<VisualisationRegistryDatasourceLayoutTileDto>
                {
                    new() { Id = 5, ColumnSpan = 1, RowSpan = -1 }
                }
            ];

            yield return
            [
                "PriorityRange",
                new List<VisualisationRegistryDatasourceLayoutTileDto>
                {
                    new() { Id = 5, ColumnSpan = 1, RowSpan = 1, Priority = -1 }
                }
            ];
        }

        [Theory]
        [MemberData(nameof(InvalidLayouts))]
        public async Task LayoutRefusesAnInvalidRequestWithTheMatchingErrorCodeAsync(string errorCode,
            List<VisualisationRegistryDatasourceLayoutTileDto> tiles)
        {
            var (_, service, registryId) = await ArrangeAsync("LayoutInvalid");

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
                {
                    VisualisationRegistryId = registryId,
                    Tiles = tiles
                }));

            ex.Result.Errors.Should().Contain(e => e.ErrorCode == errorCode);
        }

        [Fact]
        public async Task LayoutRefusesAMissingDashboardAndAMissingRequestAsync()
        {
            var (_, service, _) = await ArrangeAsync("LayoutMissing");

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
                {
                    VisualisationRegistryId = 0,
                    Tiles = [new VisualisationRegistryDatasourceLayoutTileDto { Id = 1, ColumnSpan = 1, RowSpan = 1 }]
                }));

            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "VisualisationRegistryIdInvalid");

            await Assert.ThrowsAsync<ArgumentNullException>(() => service.UpdateLayoutAsync(null));
        }

        [Fact]
        public async Task ATileKeepsItsPlacementWhenTheDatasourceIsEditedAsync()
        {
            var (_, service, registryId) = await ArrangeAsync("LayoutRoundTrip");
            var a = await InsertTileAsync(service, registryId, "Round", 1);

            await service.UpdateLayoutAsync(new VisualisationRegistryDatasourceLayoutDto
            {
                VisualisationRegistryId = registryId,
                Tiles = [Tile(a, 3, 4, 2, 2, 1)]
            });

            var read = (await service.GetByIdAsync(a.Id))!;

            read.ColumnStart.Should().Be(3);
            read.RowStart.Should().Be(4);

            read.Name += "x";
            var updated = await service.UpdateAsync(read);

            updated.ColumnStart.Should().Be(3);
            updated.RowStart.Should().Be(4);
        }
    }
}