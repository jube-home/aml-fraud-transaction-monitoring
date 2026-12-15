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
using Jube.Resources;
using Jube.Test.DefaultTemplates.Process.Support;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.DefaultTemplates.Process
{
    [Trait("Category", "Unit")]
    public sealed class DefaultProcessResourceLocalisationTests
    {
        private static readonly IStringLocalizer localiser = new ResourceManagerStringLocalizerFactory(
                Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance)
            .Create(typeof(DefaultProcessResources));

        [Fact]
        public void EveryTemplateHasANeutralNameAndDescriptionEqualToItsTemplateRow()
        {
            foreach (var row in DefaultProcessTemplateSource.Rows())
            {
                var name = localiser[$"{row.Key}.Name"];
                var description = localiser[$"{row.Key}.Description"];

                name.ResourceNotFound.Should().BeFalse(row.Key);
                description.ResourceNotFound.Should().BeFalse(row.Key);
                name.Value.Should().Be(row.Name, row.Key);
                description.Value.Should().Be(row.Description, row.Key);
            }
        }

        [Theory]
        [InlineData("ar")]
        [InlineData("es")]
        [InlineData("fr")]
        [InlineData("hi")]
        [InlineData("id")]
        [InlineData("ka")]
        [InlineData("pl")]
        [InlineData("sv")]
        [InlineData("ur")]
        public void EveryTemplateIsTranslatedInEveryLocaleWithinTheLengthOfTheColumns(string culture)
        {
            var previous = CultureInfo.CurrentUICulture;

            try
            {
                var rows = DefaultProcessTemplateSource.Rows();
                CultureInfo.CurrentUICulture = new CultureInfo(culture);

                foreach (var key in rows.Select(r => r.Key))
                {
                    foreach (var suffix in new[] { "Name", "Description" })
                    {
                        var neutral = rows.First(r => r.Key == key);
                        var translated = localiser[$"{key}.{suffix}"];

                        translated.ResourceNotFound.Should().BeFalse($"{key}.{suffix} in {culture}");
                        translated.Value.Should().NotBeNullOrWhiteSpace()
                            .And.NotBe(suffix == "Name" ? neutral.Name : neutral.Description,
                                $"{key}.{suffix} in {culture}");
                    }

                    localiser[$"{key}.Name"].Value.Length.Should().BeLessThanOrEqualTo(100, key);
                    localiser[$"{key}.Description"].Value.Length.Should().BeLessThanOrEqualTo(480, key);
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }
        }
    }
}