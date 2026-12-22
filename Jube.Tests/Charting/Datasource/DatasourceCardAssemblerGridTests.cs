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
using FluentAssertions;
using Jube.Data.Reporting.Models;
using Jube.Dto.Options;
using Jube.Dto.Repository.VisualisationRegistryDatasource;
using Jube.Service.Charts.Datasource;
using Jube.Service.Charts.Datasource.Models;
using Xunit;

namespace Jube.Test.Charting.Datasource
{
    [Trait("Category", "Unit")]
    public sealed class DatasourceCardAssemblerGridTests
    {
        private static PostgresResult Result()
        {
            return new PostgresResult(
                [
                    new PostgresColumn("Day", "text"), new PostgresColumn("Beta", "numeric"),
                    new PostgresColumn("Alpha", "numeric"), new PostgresColumn("Note", "text")
                ],
                [["Mon", 2.5, 1.5, "quiet"], ["Tue", 3.5, 2.5, "busy"]], false);
        }

        private static VisualisationRegistryDatasourceCardDto Build(string[]? hidden)
        {
            return DatasourceCardAssembler.Build(new DatasourceCardIdentity(1, Guid.NewGuid(), "Tile", 2, 2, 1),
                Result(), 5, null, null, null, true, new VisualisationRegistryDatasourceCardRequestDto(), null!,
                null, hidden);
        }

        [Fact]
        public void TheGridKeepsTheOrderOfTheSelectList()
        {
            var grid = Build(null).Grid!;

            grid.Columns.Select(c => c.Name).Should().Equal("Day", "Beta", "Alpha", "Note");
            grid.Columns.Select(c => c.Ordinal).Should().Equal(1, 2, 3, 4);
            grid.Rows[0].Should().Equal("Mon", 2.5, 1.5, "quiet");
        }

        [Fact]
        public void AHiddenColumnIsLeftOutOfTheGridAndItsValuesWithIt()
        {
            var grid = Build(["Beta"]).Grid!;

            grid.Columns.Select(c => c.Name).Should().Equal("Day", "Alpha", "Note");
            grid.Columns.Select(c => c.Ordinal).Should().Equal(1, 3, 4);
            grid.Rows.Should().HaveCount(2);
            grid.Rows[0].Should().Equal("Mon", 1.5, "quiet");
            grid.Rows[1].Should().Equal("Tue", 2.5, "busy");
        }

        [Fact]
        public void TheGridKeepsTheOrderOfTheSqlWhateverTheOrderOfTheHiddenNames()
        {
            var grid = Build(["Note", "Day"]).Grid!;

            grid.Columns.Select(c => c.Name).Should().Equal("Beta", "Alpha");
            grid.Rows[0].Should().Equal(2.5, 1.5);
        }

        [Fact]
        public void AHiddenColumnIsStillDrawnByTheChart()
        {
            var result = new PostgresResult(
                [
                    new PostgresColumn("Day", "text"), new PostgresColumn("Beta", "numeric"),
                    new PostgresColumn("Alpha", "numeric")
                ],
                [["Mon", 2.5, 1.5], ["Tue", 3.5, 2.5]], false);

            var card = DatasourceCardAssembler.Build(new DatasourceCardIdentity(1, Guid.NewGuid(), "Tile", 2, 2, 1),
                result, 5, null, DatasourceDisplayKind.Column, null, true,
                new VisualisationRegistryDatasourceCardRequestDto(), null!, null, ["Beta"]);

            card.Grid!.Columns.Select(c => c.Name).Should().Equal("Day", "Alpha");
            card.Display!.Markup.Should().Contain("Beta");
        }

        [Fact]
        public void AHiddenNameTheSqlNoLongerReturnsIsIgnored()
        {
            var grid = Build(["Gone", "Note"]).Grid!;

            grid.Columns.Select(c => c.Name).Should().Equal("Day", "Beta", "Alpha");
        }

        [Fact]
        public void NoGridIsSentWhenTheGridIsOffWhateverIsHidden()
        {
            var card = DatasourceCardAssembler.Build(new DatasourceCardIdentity(1, Guid.NewGuid(), "Tile", 2, 2, 1),
                Result(), 5, null, DatasourceDisplayKind.Column, null, false,
                new VisualisationRegistryDatasourceCardRequestDto(), null!, null, ["Beta"]);

            card.Grid.Should().BeNull();
        }
    }
}