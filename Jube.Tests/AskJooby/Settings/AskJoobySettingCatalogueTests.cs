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
using System.Reflection;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.AskJooby.Settings
{
    [Trait("Category", "Unit")]
    public sealed partial class AskJoobySettingCatalogueTests
    {
        [GeneratedRegex("\"((?:Enable)?AskJooby[A-Za-z]*)\"\\s*,\\s*(?:\"[^\"]*\"|null)")]
        private static partial Regex DictionaryKey();

        private static Dictionary<string, string?> EnvironmentDefaults()
        {
            var environment = TestDynamicEnvironment.Create();

            var field = typeof(Jube.DynamicEnvironment.DynamicEnvironment).GetField("appSettings",
                BindingFlags.Instance | BindingFlags.NonPublic).Required();

            var settings = (Dictionary<string, string>)field.GetValue(environment).Required();

            return settings.ToDictionary<KeyValuePair<string, string>, string, string?>(kv => kv.Key, kv => kv.Value,
                StringComparer.Ordinal);
        }

        private static string DynamicEnvironmentSource()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Join(directory.FullName, "Jube.App", "Jube.App.csproj")))
            {
                directory = directory.Parent;
            }

            return File.ReadAllText(Path.Join(directory.Required().FullName, "Jube.DynamicEnvironment",
                "DynamicEnvironment.cs"));
        }

        [Fact]
        public void EveryKeyIsUnique()
        {
            AskJoobySettingCatalogue.All.GroupBy(d => d.Key).Where(g => g.Count() > 1).Should().BeEmpty();
        }

        [Fact]
        public void EveryEditableNumericSettingHasARangeAndEveryLimitHasAMinimumOfOne()
        {
            foreach (var definition in
                     AskJoobySettingCatalogue.All.Where(d => d is { IsNumeric: true, Editable: true }))
            {
                definition.Min.Should().NotBeNull(definition.Key);
                definition.Max.Should().NotBeNull(definition.Key);
                definition.Min!.Value.Should().BeLessThanOrEqualTo(definition.Max!.Value, definition.Key);
            }

            foreach (var definition in AskJoobySettingCatalogue.All.Where(d => d.IsLimit))
            {
                definition.Min!.Value.Should().BeGreaterThanOrEqualTo(1,
                    $"{definition.Key} is a limit and zero must never mean unlimited");
            }
        }

        [Fact]
        public void EveryDefinitionCarriesALabelAndADescriptionAndAKnownMode()
        {
            foreach (var definition in AskJoobySettingCatalogue.All)
            {
                definition.Label.Should().NotBeNullOrWhiteSpace(definition.Key);
                definition.Description.Should().NotBeNullOrWhiteSpace(definition.Key);
                Enum.IsDefined(definition.Mode).Should().BeTrue(definition.Key);
            }
        }

        [Fact]
        public void EveryDefaultParsesAndSitsInsideItsOwnRange()
        {
            foreach (var definition in AskJoobySettingCatalogue.All.Where(d =>
                         d.Default is not null && d.Type != AskJoobySettingType.String))
            {
                AskJoobySettingValues.Validate(definition, definition.Default, out _)
                    .Should().Be(AskJoobySettingProblem.None, definition.Key);
            }
        }

        [Fact]
        public void NoSecretCanBeOverriddenInTheApplication()
        {
            AskJoobySettingCatalogue.All.Where(d => d.Secret).Should().OnlyContain(d => !d.Editable);
        }

        [Fact]
        public void EveryCatalogueDefaultEqualsTheDynamicEnvironmentDictionaryDefault()
        {
            var defaults = EnvironmentDefaults();

            foreach (var definition in AskJoobySettingCatalogue.All)
            {
                defaults.Should().ContainKey(definition.Key);

                var fromDictionary = defaults[definition.Key];

                if (definition.Default is null || fromDictionary is null ||
                    definition.Type == AskJoobySettingType.String)
                {
                    ((object?)fromDictionary).Should().Be(definition.Default, definition.Key);

                    continue;
                }

                AskJoobySettingValues.Validate(definition, fromDictionary, out var normalised)
                    .Should().Be(AskJoobySettingProblem.None, definition.Key);

                AskJoobySettingValues.Validate(definition, definition.Default, out var expected);

                normalised.Should().Be(expected,
                    $"{definition.Key} must carry the same default in the catalogue and the environment dictionary");
            }
        }

        [Fact]
        public void TheCodeFallbackForTheNumberOfBitesIsTheCatalogueAndDictionaryDefault()
        {
            AskJoobySettingCatalogue.Get("AskJoobyRagTopK").Default
                .Should().Be(
                    Jube.AskJooby.Rag.RagDefaults.TopK.ToString(System.Globalization.CultureInfo.InvariantCulture));

            EnvironmentDefaults()["AskJoobyRagTopK"]
                .Should().Be(
                    Jube.AskJooby.Rag.RagDefaults.TopK.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        [Fact]
        public void TheRelevanceFloorIsOffUntilItIsCalibrated()
        {
            var floor = AskJoobySettingCatalogue.Get("AskJoobyRelevanceFloor");

            floor.Default.Should().BeNull();
            floor.Type.Should().Be(AskJoobySettingType.Decimal);
            EnvironmentDefaults()["AskJoobyRelevanceFloor"].Should().BeNull();
        }

        [Fact]
        public void EveryAskJoobyKeyInTheEnvironmentDictionaryIsInTheCatalogue()
        {
            var inSource = DictionaryKey().Matches(DynamicEnvironmentSource()).Select(m => m.Groups[1].Value).Distinct()
                .ToList();

            inSource.Should().NotBeEmpty();

            inSource.Where(key => !AskJoobySettingCatalogue.TryGet(key, out _)).Should().BeEmpty(
                "a new Ask Jooby environment variable must be given a catalogue entry so it can be seen, versioned and documented");
        }
    }
}