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
using System.IO;
using System.Linq;
using System.Xml.Linq;
using FluentAssertions;
using Jube.AskJooby.Settings;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.AskJooby.Settings
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobySettingResourceLocalisationTests
    {
        private static readonly string[] cultures = ["ar", "fr", "hi", "id", "ka", "pl", "sv", "ur"];

        private static Dictionary<string, string> Load(string culture)
        {
            var file = Path.Combine(PenTestPaths.RepositoryRoot, "Jube.Resources",
                culture.Length == 0
                    ? "AskJoobySettingResources.resx"
                    : $"AskJoobySettingResources.{culture}.resx");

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
        public void TheEnglishFileHoldsALabelAndADescriptionForEveryCatalogueSettingAndNothingElse()
        {
            var english = Load("");

            var expected = AskJoobySettingCatalogue.All
                .SelectMany(s => new[] { $"{s.Key}.Label", $"{s.Key}.Description" }).ToList();

            english.Keys.Should().BeEquivalentTo(expected);

            foreach (var definition in AskJoobySettingCatalogue.All)
            {
                english[$"{definition.Key}.Label"].Should().Be(definition.Label);
                english[$"{definition.Key}.Description"].Should().Be(definition.Description);
            }
        }

        [Theory]
        [MemberData(nameof(Cultures))]
        public void EveryLanguageHasExactlyTheSameKeysAsEnglishAndIsTranslatedNotCopied(string culture)
        {
            var english = Load("");
            var translated = Load(culture);

            translated.Keys.Should().BeEquivalentTo(english.Keys, culture);

            foreach (var (key, value) in translated)
            {
                value.Should().NotBeNullOrWhiteSpace($"{culture} {key}");
                value.Should().NotBe(english[key], $"{culture} {key} must be translated, not copied");
            }
        }
    }
}
