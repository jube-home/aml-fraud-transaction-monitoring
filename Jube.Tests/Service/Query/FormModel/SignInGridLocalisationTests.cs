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

using System.Globalization;
using System.Linq;
using FluentAssertions;
using Jube.Dto.Forms;
using Jube.Resources;
using Jube.Service.Query.GridModel;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Query.FormModel
{
    [Trait("Category", "Unit")]
    public sealed class SignInGridLocalisationTests
    {
        private static readonly string[] areas = ["UserLogin", "UserLogout"];

        private static bool SameWordInThatLanguage(string culture, string field)
        {
            return field == "id" || (field == "sessionSeconds" && culture is "fr" or "sv") ||
                   (field == "message" && culture == "fr");
        }

        [Theory]
        [InlineData("fr")]
        [InlineData("sv")]
        [InlineData("pl")]
        [InlineData("id")]
        [InlineData("hi")]
        [InlineData("ka")]
        [InlineData("ar")]
        [InlineData("ur")]
        [InlineData("es")]
        public void TheSignInGridsShowTheirTitleHeadingsAndSearchLabelInEveryLocale(string culture)
        {
            var previous = CultureInfo.CurrentUICulture;

            try
            {
                CultureInfo.CurrentUICulture = new CultureInfo(culture);

                var strings = new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                    NullLoggerFactory.Instance).Create(typeof(FormModelResources));
                var registry = GridModelRegistry.Build(typeof(GridEndpointAttribute).Assembly);

                foreach (var area in areas)
                {
                    registry.TryGet(area, out var english).Should().BeTrue();
                    registry.TryGetLocalised(area, culture, strings, out var localised).Should().BeTrue();

                    localised!.Title.Should().NotBe(english!.Title, $"{culture} {area} title");
                    localised.Search!.Label.Should().NotBe(english.Search!.Label, $"{culture} {area} search");

                    foreach (var column in english.Columns)
                    {
                        var shown = localised.Columns.Single(c => c.Field == column.Field);

                        if (SameWordInThatLanguage(culture, column.Field))
                        {
                            continue;
                        }

                        shown.Title.Should().NotBe(column.Title, $"{culture} {area} {column.Field}");
                    }
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }
        }
    }
}
