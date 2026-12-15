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
using Jube.Dto.Options;
using Jube.Resources;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyBenchmarkResourcesLocalisationTests
    {
        private static readonly string[] cultures = ["ar", "es", "fr", "hi", "id", "ka", "pl", "sv", "ur"];

        private static Dictionary<string, string> Load(string resource, string culture)
        {
            var file = Path.Combine(PenTestPaths.RepositoryRoot, "Jube.Resources",
                culture.Length == 0 ? $"{resource}.resx" : $"{resource}.{culture}.resx");

            return XDocument.Load(file).Root!.Elements("data")
                .ToDictionary(k => (string)k.Attribute("name")!, v => v.Element("value")!.Value);
        }

        public static TheoryData<string, string> Resources()
        {
            var data = new TheoryData<string, string>();

            foreach (var resource in new[]
                     {
                         nameof(AskJoobyModelProfileResources), nameof(AskJoobyBenchmarkInstanceResources),
                         nameof(AskJoobyBenchmarkProbeResources)
                     })
            {
                foreach (var culture in cultures)
                {
                    data.Add(resource, culture);
                }
            }

            return data;
        }

        [Theory]
        [InlineData(nameof(AskJoobyModelProfileResources))]
        [InlineData(nameof(AskJoobyBenchmarkInstanceResources))]
        [InlineData(nameof(AskJoobyBenchmarkProbeResources))]
        public void EveryConstantOfAResourceClassHasAnEnglishValueAndNothingElseDoes(string resource)
        {
            var type = typeof(AskJoobyModelProfileResources).Assembly.GetType($"Jube.Resources.{resource}")!;
            var constants = type.GetFields().Select(s => (string)s.GetRawConstantValue()!).ToList();

            Load(resource, string.Empty).Keys.Should().BeEquivalentTo(constants);
        }

        [Theory]
        [MemberData(nameof(Resources))]
        public void EveryLanguageHasExactlyTheSameKeysAsEnglishAndIsTranslatedNotCopied(string resource, string culture)
        {
            var english = Load(resource, string.Empty);
            var translated = Load(resource, culture);

            translated.Keys.Should().BeEquivalentTo(english.Keys, $"{resource} {culture}");

            foreach (var (key, value) in translated)
            {
                value.Should().NotBeNullOrWhiteSpace($"{culture} {key}");
                value.Should().NotBe(english[key], $"{culture} {key} must be translated, not copied");
            }
        }

        [Fact]
        public void EveryProbeHasATitleAMeaningAndBothHintsInEnglish()
        {
            var english = Load(nameof(AskJoobyBenchmarkProbeResources), string.Empty);

            foreach (var probe in Enum.GetValues<AskJoobyCompatibilityProbe>())
            {
                foreach (var suffix in new[] { "Title", "Meaning", "HintWarning", "HintFailed" })
                {
                    english.Should().ContainKey(probe + suffix);
                }
            }
        }

        [Fact]
        public void EveryStopCauseErrorCodeAndAskErrorKindHasAnEnglishText()
        {
            var english = Load(nameof(AskJoobyBenchmarkInstanceResources), string.Empty);

            foreach (var cause in Enum.GetValues<AskJoobyBenchmarkStopCause>())
            {
                english.Should().ContainKey("StopCause" + cause);
            }

            foreach (var error in Enum.GetValues<AskJoobyBenchmarkError>())
            {
                english.Should().ContainKey("Error" + error);
            }

            foreach (var error in Enum.GetValues<AskJoobyBenchmarkAskError>())
            {
                english.Should().ContainKey("AskError" + error);
            }
        }
    }
}
