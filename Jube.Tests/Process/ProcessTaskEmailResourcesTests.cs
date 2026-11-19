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
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Resources;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessTaskEmailResourcesTests
    {
        private static readonly ResourceManager Strings = new(typeof(ProcessTaskEmailResources));

        private static readonly string[] Keys =
        [
            .. typeof(ProcessTaskEmailResources).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(f => (string)f.GetRawConstantValue()!)
        ];

        private static string[] Placeholders(string text) =>
            [.. Regex.Matches(text, @"\{\d+\}").Select(m => m.Value).OrderBy(v => v)];

        [Theory]
        [InlineData("pl")]
        [InlineData("ar")]
        [InlineData("ka")]
        [InlineData("id")]
        [InlineData("sv")]
        [InlineData("ur")]
        [InlineData("hi")]
        [InlineData("fr")]
        public void EveryTaskEmailTextIsTranslatedWithTheSamePlaceholdersAsTheEnglish(string culture)
        {
            var set = Strings.GetResourceSet(CultureInfo.GetCultureInfo(culture), true, false)!;

            foreach (var key in Keys)
            {
                var english = Strings.GetString(key, CultureInfo.InvariantCulture)!;
                var translated = set.GetString(key);

                translated.Should().NotBeNullOrWhiteSpace($"{culture} has no {key}");
                translated.Should().NotBe(english, $"{culture} {key} is still the English text");
                Placeholders(translated!).Should().Equal(Placeholders(english), $"{culture} {key} changed the placeholders");
            }

            set.Cast<System.Collections.DictionaryEntry>().Select(e => (string)e.Key).Should()
                .BeEquivalentTo(Keys, $"{culture} carries exactly the keys of the English text");
        }

        [Fact]
        public void TheEnglishTextCarriesEveryKey()
        {
            Keys.Should().HaveCount(8);

            foreach (var key in Keys)
            {
                Strings.GetString(key, CultureInfo.InvariantCulture).Should().NotBeNullOrWhiteSpace(key);
            }
        }
    }
}
