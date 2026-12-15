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
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Jube.Resources;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Unit")]
    public sealed class PreservationResourceLocalisationTests
    {
        private static readonly string[] cultures = ["", "ar", "es", "fr", "hi", "id", "ka", "pl", "sv", "ur"];

        public static readonly string[] NewKeys =
        [
            PreservationResources.WarningRunAsUserMissing,
            PreservationResources.WarningProcessDefinitionSkipped,
            PreservationResources.BlockerProcessDefinitionRefused,
            PreservationResources.ProcessDefinitionRefused
        ];

        public static TheoryData<string> Keys()
        {
            var data = new TheoryData<string>();

            foreach (var key in NewKeys)
            {
                data.Add(key);
            }

            return data;
        }

        private static readonly string[] jobKeys =
        [
            PreservationResources.BeforeImportSnapshotTooLarge,
            PreservationResources.ExportUnpackedTooLarge,
            PreservationResources.ExportUnpackedTooLargeNoOption,
            PreservationResources.LargeSectionsNotCompared,
            PreservationResources.OperationFailed,
            PreservationResources.OperationStale,
            PreservationResources.OperationStartAgain,
            PreservationResources.OperationQueueFull,
            PreservationResources.OperationFinished,
            PreservationResources.OperationKeyUnavailable,
            PreservationResources.PackageQuotaFull,
            PreservationResources.PackageNotFound,
            PreservationResources.PackageSequence,
            PreservationResources.PackageChunkSize,
            PreservationResources.PackageChunkHash,
            PreservationResources.PackageWrongState,
            PreservationResources.PackageInUse
        ];

        public static TheoryData<string> JobKeys()
        {
            var data = new TheoryData<string>();

            foreach (var key in jobKeys)
            {
                data.Add(key);
            }

            return data;
        }

        private static string Value(string culture, string key)
        {
            var file = Path.Combine(Security.PenTest.PenTestPaths.RepositoryRoot, "Jube.Resources",
                culture.Length == 0 ? "PreservationResources.resx" : $"PreservationResources.{culture}.resx");

            return XDocument.Load(file).Root!.Elements("data").Single(s => (string?)s.Attribute("name") == key)
                .Element("value")!.Value;
        }

        private static string[] Placeholders(string value)
        {
            return [.. Regex.Matches(value, @"\{\d+\}").Select(s => s.Value).Distinct().Order(StringComparer.Ordinal)];
        }

        [Theory]
        [MemberData(nameof(Keys))]
        public void EachNewMessageExistsInAllTenLanguagesWithTheSamePlaceholders(string key)
        {
            var english = Value("", key);

            english.Should().NotBeNullOrWhiteSpace();

            foreach (var culture in cultures.Skip(1))
            {
                var translated = Value(culture, key);

                translated.Should().NotBeNullOrWhiteSpace(culture);
                translated.Should().NotBe(english, $"{culture} must be translated, not copied");
                Placeholders(translated).Should().Equal(Placeholders(english), culture);
            }
        }

        [Theory]
        [MemberData(nameof(Keys))]
        public void EachNewMessageFormatsWithItsArgumentsInEveryLanguage(string key)
        {
            foreach (var culture in cultures)
            {
                var text = string.Format(CultureInfo.InvariantCulture, Value(culture, key), "pres-review", "Refused");

                text.Should().Contain("pres-review", culture);
            }
        }

        [Theory]
        [MemberData(nameof(JobKeys))]
        public void EachJobMessageExistsInAllTenLanguagesWithTheSamePlaceholders(string key)
        {
            var english = Value("", key);

            english.Should().NotBeNullOrWhiteSpace();

            foreach (var culture in cultures.Skip(1))
            {
                var translated = Value(culture, key);

                translated.Should().NotBeNullOrWhiteSpace(culture);
                translated.Should().NotBe(english, $"{culture} must be translated, not copied");
                Placeholders(translated).Should().Equal(Placeholders(english), culture);
            }
        }
    }
}
