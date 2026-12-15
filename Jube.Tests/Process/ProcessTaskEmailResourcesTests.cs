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
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Resources;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed partial class ProcessTaskEmailResourcesTests
    {
        private static readonly ResourceManager strings = new(typeof(ProcessTaskEmailResources));

        private static readonly string[] keys =
        [
            .. typeof(ProcessTaskEmailResources).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(f => (string)f.GetRawConstantValue()!)
        ];

        private static string[] Placeholders(string text) =>
            [.. PlaceholderPattern().Matches(text).Select(m => m.Value).OrderBy(v => v, StringComparer.Ordinal)];

        [GeneratedRegex(@"\{\d+\}")]
        private static partial Regex PlaceholderPattern();

        [Theory]
        [InlineData("pl")]
        [InlineData("ar")]
        [InlineData("ka")]
        [InlineData("id")]
        [InlineData("sv")]
        [InlineData("ur")]
        [InlineData("hi")]
        [InlineData("fr")]
        [InlineData("es")]
        public void EveryTaskEmailTextIsTranslatedWithTheSamePlaceholdersAsTheEnglish(string culture)
        {
            var set = strings.GetResourceSet(CultureInfo.GetCultureInfo(culture), true, false)!;

            foreach (var key in keys)
            {
                var english = strings.GetString(key, CultureInfo.InvariantCulture)!;
                var translated = set.GetString(key);

                translated.Should().NotBeNullOrWhiteSpace($"{culture} has no {key}");
                translated.Should().NotBe(english, $"{culture} {key} is still the English text");
                Placeholders(translated!).Should()
                    .Equal(Placeholders(english), $"{culture} {key} changed the placeholders");
            }

            set.Cast<System.Collections.DictionaryEntry>().Select(e => (string)e.Key).Should()
                .BeEquivalentTo(keys, $"{culture} carries exactly the keys of the English text");
        }

        [Fact]
        public void TheEnglishTextCarriesEveryKey()
        {
            keys.Should().HaveCount(8);

            foreach (var key in keys)
            {
                strings.GetString(key, CultureInfo.InvariantCulture).Should().NotBeNullOrWhiteSpace(key);
            }
        }
    }
}