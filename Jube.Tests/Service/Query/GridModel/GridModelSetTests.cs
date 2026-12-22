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
using System.Text.Json;
using FluentAssertions;
using Jube.App.Wire;
using Jube.Dto.Forms;
using Jube.Dto.Query.GridModel;
using Jube.Service.Query.GridModel;
using Jube.Test.Service.Query.FormModel;
using MessagePack;
using Xunit;

namespace Jube.Test.Service.Query.GridModel
{
    [Trait("Category", "Unit")]
    public sealed class GridModelSetTests
    {
        private const string Stage = "ArchiverStagePerformanceCounter";
        private const string Log = "ApplicationLogEntry";
        private const string Activity = "PostgresActivity";

        private static readonly JsonSerializerOptions web = new(JsonSerializerDefaults.Web);

        private static readonly GridModelRegistry registry =
            GridModelRegistry.Build(typeof(GridEndpointAttribute).Assembly);

        private static readonly DictionaryLocalizer english = new(new Dictionary<string, string>());

        public static IEnumerable<object[]> Areas()
        {
            return registry.Areas.Order().Select(area => new object[] { area });
        }

        private static IEnumerable<string> Names(IEnumerable<GridModelDto> models)
        {
            return models.Select(model => model.Area);
        }

        [Fact]
        public void OnlyTheAreasPassedInAreReturned()
        {
            var set = registry.GetSetLocalised([Stage, Log], "en", english);

            Names(set.Models).Should().BeEquivalentTo(Stage, Log);
        }

        [Fact]
        public void UnknownAreaNamesAreIgnored()
        {
            var set = registry.GetSetLocalised(["NoSuchArea", "All", "", Log], "en", english);

            Names(set.Models).Should().Equal(Log);
            set.EntityTag.Should().Be(registry.GetSetLocalised([Log], "en", english).EntityTag);
        }

        [Fact]
        public void DuplicatesAndCaseVariantsCollapseToOneModelUnderItsOwnName()
        {
            var set = registry.GetSetLocalised([Log, Log, Log.ToLowerInvariant(), Log.ToUpperInvariant()], "en",
                english);

            Names(set.Models).Should().Equal(Log);
        }

        [Fact]
        public void TheModelsAreOrderedByAreaWhateverOrderTheyWereAskedIn()
        {
            var shuffled = registry.Areas.OrderBy(_ => new Random(20261218).Next()).Reverse().ToList();

            var set = registry.GetSetLocalised(shuffled, "en", english);

            Names(set.Models).Should().Equal(registry.Areas.Order(StringComparer.OrdinalIgnoreCase));
        }

        [Fact]
        public void TheSameSetAskedInAnotherOrderAndCasingHasTheSameTag()
        {
            var first = registry.GetSetLocalised([Stage, Log, Activity], "en", english);
            var second = registry.GetSetLocalised([Activity.ToLowerInvariant(), Log, Stage, Log], "en", english);

            second.EntityTag.Should().Be(first.EntityTag);
        }

        [Fact]
        public void TheTagIsSixteenHexDigitsInQuotesAndTheSameFromAFreshRegistry()
        {
            var first = registry.GetSetLocalised([Stage, Log], "en", english);
            var second = GridModelRegistry.Build(typeof(GridEndpointAttribute).Assembly)
                .GetSetLocalised([Stage, Log], "en", english);

            first.EntityTag.Should().MatchRegex("^\"[0-9A-F]{16}\"$");
            second.EntityTag.Should().Be(first.EntityTag);
        }

        [Fact]
        public void EveryDifferentAreaSetHasADifferentTag()
        {
            string[][] sets = [[], [Stage], [Log], [Activity], [Stage, Log], [Stage, Activity], [Stage, Log, Activity]];

            sets.Select(areas => registry.GetSetLocalised(areas, "en", english).EntityTag)
                .Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void TheSameSetInAnotherCultureHasAnotherTag()
        {
            registry.GetSetLocalised([Stage], "pl", english).EntityTag.Should()
                .NotBe(registry.GetSetLocalised([Stage], "en", english).EntityTag);
        }

        [Fact]
        public void ChangedWordingChangesTheTag()
        {
            var translated = new DictionaryLocalizer(new Dictionary<string, string>
            {
                [Stage + ".title"] = "Another title"
            });
            var fresh = GridModelRegistry.Build(typeof(GridEndpointAttribute).Assembly);

            var set = fresh.GetSetLocalised([Stage], "en", translated);

            set.Models.Single().Title.Should().Be("Another title");
            set.EntityTag.Should().NotBe(registry.GetSetLocalised([Stage], "en", english).EntityTag);
        }

        [Fact]
        public void NoPermittedAreaGivesAnEmptyListThatStillCarriesATag()
        {
            var set = registry.GetSetLocalised([], "en", english);

            set.Models.Should().BeEmpty();
            set.EntityTag.Should().MatchRegex("^\"[0-9A-F]{16}\"$");
        }

        [Fact]
        public void EachModelInTheSetIsTheOneTheSingleAreaReadGives()
        {
            var fresh = GridModelRegistry.Build(typeof(GridEndpointAttribute).Assembly);
            var set = fresh.GetSetLocalised(fresh.Areas, "pl", english);

            foreach (var model in set.Models)
            {
                fresh.TryGetLocalised(model.Area, "pl", english, out var single).Should().BeTrue();
                single.Should().BeSameAs(model);
            }
        }

        [Fact]
        public void NoAreaIsCalledAllSoTheBatchRouteHidesNoGrid()
        {
            registry.Areas.Should().NotContain(area => area.Equals("All", StringComparison.OrdinalIgnoreCase));
        }

        [Theory]
        [MemberData(nameof(Areas))]
        public void EveryGridModelSurvivesAWireRoundTripUnchanged(string area)
        {
            var models = registry.GetSetLocalised([area], "en", english).Models.ToList();

            foreach (var options in new[] { WireSerializer.Options, WireSerializer.Lz4Options })
            {
                var decoded = MessagePackSerializer.Deserialize<List<GridModelDto>>(
                    MessagePackSerializer.Serialize(models, options), options);

                JsonSerializer.Serialize(decoded, web).Should().Be(JsonSerializer.Serialize(models, web));
            }
        }

        [Fact]
        public void TheWholeSetSurvivesACompressedWireRoundTripUnchanged()
        {
            var models = registry.GetSetLocalised(registry.Areas, "en", english).Models.ToList();

            var bytes = MessagePackSerializer.Serialize(models, WireSerializer.Lz4Options);
            var decoded = MessagePackSerializer.Deserialize<List<GridModelDto>>(bytes, WireSerializer.Lz4Options);

            WireSerializer.IsLz4Block(bytes).Should().BeTrue();
            JsonSerializer.Serialize(decoded, web).Should().Be(JsonSerializer.Serialize(models, web));
        }
    }
}
