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
using System.Globalization;
using System.Linq;
using System.Resources;
using FluentAssertions;
using Jube.Resources;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;

namespace Jube.Test.DefaultTemplates.Visualisation
{
    [Trait("Category", "Unit")]
    public sealed class DefaultVisualisationResourceLocalisationTests
    {
        private static readonly SeededLibrary library = SeededVisualisationSource.Load();

        private static readonly ResourceManager manager = new(typeof(DefaultVisualisationResources));

        public static TheoryData<string> Cultures()
        {
            return new TheoryData<string> { "ar", "es", "fr", "hi", "id", "ka", "pl", "sv", "ur" };
        }

        private static Dictionary<string, string> Neutral()
        {
            return Read(CultureInfo.InvariantCulture);
        }

        private static Dictionary<string, string> Read(CultureInfo culture)
        {
            var set = manager.GetResourceSet(culture, true, false);

            if (set is null)
            {
                return [];
            }

            return set.Cast<System.Collections.DictionaryEntry>()
                .ToDictionary(e => (string)e.Key, e => (string)e.Value!, StringComparer.Ordinal);
        }

        private static IEnumerable<string> ExpectedKeys()
        {
            foreach (var r in library.Registries)
            {
                yield return r.Key + ".Name";
                yield return r.Key + ".Description";

                foreach (var p in r.Parameters)
                {
                    yield return p.Key + ".Description";
                }

                foreach (var d in r.Datasources)
                {
                    yield return d.Key + ".Name";
                    yield return d.Key + ".Description";
                }
            }
        }

        [Fact]
        public void EveryTemplateKeyHasANameAndADescriptionInTheNeutralResourceAndNothingElseIsThere()
        {
            var neutral = Neutral();
            var expected = ExpectedKeys().ToList();

            expected.Where(k => !neutral.TryGetValue(k, out var value) || string.IsNullOrWhiteSpace(value)).Should().BeEmpty();
            neutral.Keys.Except(expected).Should().BeEmpty();
            neutral.Should().HaveCount(501);
        }

        [Fact]
        public void TheEnglishResourceEqualsTheTemplateSeedForEveryKey()
        {
            var neutral = Neutral();
            var offenders = new List<string>();

            foreach (var r in library.Registries)
            {
                if (neutral[r.Key + ".Name"] != r.Name || neutral[r.Key + ".Description"] != r.Description)
                {
                    offenders.Add(r.Key);
                }

                offenders.AddRange(r.Parameters.Where(p => neutral[p.Key + ".Description"] != p.Description)
                    .Select(p => p.Key));
                offenders.AddRange(r.Datasources.Where(d => neutral[d.Key + ".Name"] != d.Name ||
                                                            neutral[d.Key + ".Description"] != d.Description)
                    .Select(d => d.Key));
            }

            offenders.Should().BeEmpty();
        }

        [Theory]
        [MemberData(nameof(Cultures))]
        public void EveryLocaleHasExactlyTheKeysOfTheNeutralResourceTranslatedAndNotCopied(string culture)
        {
            var neutral = Neutral();
            var translated = Read(new CultureInfo(culture));

            translated.Keys.Should().BeEquivalentTo(neutral.Keys);
            translated.Where(kv => string.IsNullOrWhiteSpace(kv.Value)).Select(kv => kv.Key).Should().BeEmpty();

            translated.Where(kv => kv.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length > 3 &&
                                   kv.Value == neutral[kv.Key]).Select(kv => kv.Key).Should().BeEmpty();
        }

        [Theory]
        [MemberData(nameof(Cultures))]
        public void EveryLocalisedNameIsShortTrimmedAndUniqueAmongTheRegistriesAndWithinItsRegistry(string culture)
        {
            var translated = Read(new CultureInfo(culture));
            var offenders = new List<string>();

            foreach (var r in library.Registries)
            {
                var names = new List<string> { translated[r.Key + ".Name"] };
                var tiles = r.Datasources.Select(d => translated[d.Key + ".Name"]).ToList();

                offenders.AddRange(names.Concat(tiles).Where(n => n.Length > 255 || n != n.Trim())
                    .Select(n => r.Key + " " + n));
                offenders.AddRange(tiles.GroupBy(n => n, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1)
                    .Select(g => r.Key + " repeated " + g.Key));
                offenders.AddRange(r.Datasources.Where(d => translated[d.Key + ".Description"].Length > 500)
                    .Select(d => d.Key));
            }

            offenders.AddRange(library.Registries.Select(r => translated[r.Key + ".Name"])
                .GroupBy(n => n, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1)
                .Select(g => "registry " + g.Key));

            offenders.Should().BeEmpty();
        }
    }
}