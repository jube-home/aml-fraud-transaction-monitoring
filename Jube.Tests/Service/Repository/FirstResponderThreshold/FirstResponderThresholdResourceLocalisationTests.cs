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

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Jube.Resources;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Service.Repository.FirstResponderThreshold
{
    [Trait("Category", "Unit")]
    public sealed class FirstResponderThresholdResourceLocalisationTests
    {
        private static readonly string[] cultures = ["ar", "es", "fr", "hi", "id", "ka", "pl", "sv", "ur"];
        private static readonly Regex placeholder = new(@"\{\d+\}", RegexOptions.Compiled);

        private static Dictionary<string, string> Load(string culture)
        {
            var file = Path.Combine(PenTestPaths.RepositoryRoot, "Jube.Resources",
                culture.Length == 0
                    ? "FirstResponderThresholdResources.resx"
                    : $"FirstResponderThresholdResources.{culture}.resx");

            return XDocument.Load(file).Root!.Elements("data")
                .ToDictionary(k => (string)k.Attribute("name")!, v => v.Element("value")!.Value);
        }

        public static TheoryData<string> Cultures()
        {
            var data = new TheoryData<string>();

            foreach (var culture in cultures)
            {
                data.Add(culture);
            }

            return data;
        }

        [Fact]
        public void TheEnglishFileHoldsExactlyTheKeysTheResourceClassNames()
        {
            var expected = typeof(FirstResponderThresholdResources).GetFields()
                .Where(w => w.IsLiteral).Select(s => (string)s.GetRawConstantValue()!);

            Load("").Keys.Should().BeEquivalentTo(expected);
        }

        [Theory]
        [MemberData(nameof(Cultures))]
        public void EveryLanguageHasTheSameKeysAndPlaceholdersAsEnglishAndIsTranslated(string culture)
        {
            var english = Load("");
            var translated = Load(culture);

            translated.Keys.Should().BeEquivalentTo(english.Keys, culture);

            foreach (var (key, value) in translated)
            {
                value.Should().NotBeNullOrWhiteSpace($"{culture} {key}");
                value.Should().NotBe(english[key], $"{culture} {key} must be translated, not copied");
                placeholder.Matches(value).Select(s => s.Value).Should()
                    .BeEquivalentTo(placeholder.Matches(english[key]).Select(s => s.Value), $"{culture} {key}");
            }
        }
    }
}
