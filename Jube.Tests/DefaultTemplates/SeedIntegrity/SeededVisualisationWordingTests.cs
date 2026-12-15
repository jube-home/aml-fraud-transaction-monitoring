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
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Unit")]
public sealed class SeededVisualisationWordingTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    private static IEnumerable<(string Kind, string Name)> Names()
    {
        foreach (var r in library.Registries)
        {
            yield return ("registry", r.Name);

            foreach (var d in r.Datasources)
            {
                yield return ("datasource", d.Name);
            }

            foreach (var p in r.Parameters)
            {
                yield return ("parameter", p.Name);
            }
        }
    }

    [Fact]
    public void NamesHaveNoDoubleSpaceNoTrailingPunctuationAreShortAndStartWithACapital()
    {
        Names().Where(n => n.Name.Contains("  ", StringComparison.Ordinal) || Regex.IsMatch(n.Name, @"[.,;!?]$") ||
                           n.Name.Length > 100 || !char.IsUpper(n.Name[0]))
            .Select(n => n.Kind + " " + n.Name).Should().BeEmpty();
    }

    [Fact]
    public void NoTwoDatasourceNamesDifferOnlyInCaseOrSpacing()
    {
        library.Datasources.Select(d => d.Name).Distinct(StringComparer.Ordinal)
            .GroupBy(n => Regex.Replace(n.ToLowerInvariant(), @"\s+", string.Empty)).Where(g => g.Count() > 1)
            .Select(g => string.Join(" / ", g)).Should().BeEmpty();
    }

    [Fact]
    public void EverySeriesNameFitsAPostgresIdentifierAndIsUniqueInItsDatasource()
    {
        var offenders = library.Datasources.SelectMany(d => d.Series
            .Where(s => System.Text.Encoding.UTF8.GetByteCount(s.Name) > 63 || s.Name.Length == 0)
            .Select(s => d.Display + " / " + s.Name)).ToList();

        offenders.AddRange(library.Datasources
            .Where(d => d.Series.GroupBy(s => s.Name, StringComparer.Ordinal).Any(g => g.Count() > 1))
            .Select(d => d.Display + " duplicate series"));

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void TheStableKeysAreUniqueAcrossTheLibrary()
    {
        var keys = new List<string>();

        foreach (var r in library.Registries)
        {
            keys.Add(SeededInventory.RegistryKey(r.Name));
            keys.AddRange(r.Datasources.Select(d => SeededInventory.DatasourceKey(r, d)));
            keys.AddRange(r.Parameters.Select(p => SeededInventory.ParameterKey(r, p)));
        }

        keys.GroupBy(k => k).Where(g => g.Count() > 1).Select(g => g.Key).Should().BeEmpty();
        keys.Should().HaveCount(library.Registries.Count + library.Datasources.Count() + library.Parameters.Count());
    }

    [Fact]
    public void EveryTemplateIsNonEmptyAndNoLongerThanTheTileCanSensiblyHold()
    {
        var templates = library.Datasources.Where(d => d.TemplateText is not null).ToList();

        templates.Should().NotBeEmpty();
        templates.Where(d => d.TemplateText!.Trim().Length == 0 || d.TemplateText.Length > 20000).Select(d => d.Display)
            .Should().BeEmpty();
    }
}