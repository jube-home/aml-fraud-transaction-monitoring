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
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Jube.Resources;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Service.AskJoobyRagChunk
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyRagCorpusResourceLocalisationTests
    {
        private static readonly string[] cultures = ["ar", "es", "fr", "hi", "id", "ka", "pl", "sv", "ur"];

        private static readonly string[] keys =
        [
            AskJoobyRagCorpusResources.NothingApplied, AskJoobyRagCorpusResources.Loading
        ];

        private static Dictionary<string, string> Load(string culture)
        {
            var file = Path.Combine(PenTestPaths.RepositoryRoot, "Jube.Resources",
                culture.Length == 0
                    ? "AskJoobyRagCorpusResources.resx"
                    : $"AskJoobyRagCorpusResources.{culture}.resx");

            return XDocument.Load(file).Root!.Elements("data")
                .ToDictionary(k => (string)k.Attribute("name")!, v => v.Element("value")!.Value);
        }

        private static string[] Placeholders(string value)
        {
            return [.. Regex.Matches(value, @"\{\d+\}").Select(m => m.Value).OrderBy(v => v, StringComparer.Ordinal)];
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
        public void TheEnglishFileHoldsExactlyTheKeysTheCodeNamesAndEachSaysTheCudIsNotChewedYet()
        {
            var english = Load("");

            english.Keys.Should().BeEquivalentTo(keys);

            foreach (var value in english.Values)
            {
                value.Should().Contain("chew the cud").And.Contain("Pasture");
            }
        }

        [Theory]
        [MemberData(nameof(Cultures))]
        public void EveryLanguageHasTheSameKeysAndPlaceholdersAsEnglishAndIsTranslatedNotCopied(string culture)
        {
            var english = Load("");
            var translated = Load(culture);

            translated.Keys.Should().BeEquivalentTo(english.Keys, culture);

            foreach (var (key, value) in translated)
            {
                value.Should().NotBeNullOrWhiteSpace($"{culture} {key}");
                value.Should().NotBe(english[key], $"{culture} {key} must be translated, not copied");
                Placeholders(value).Should().Equal(Placeholders(english[key]), $"{culture} {key} keeps its figures");
            }
        }
    }
}
