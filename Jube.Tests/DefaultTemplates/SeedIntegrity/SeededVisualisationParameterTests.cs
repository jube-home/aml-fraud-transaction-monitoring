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
using FluentAssertions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Unit")]
public sealed class SeededVisualisationParameterTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [Fact]
    public void EveryDeclaredParameterIsUsedByAtLeastOneDatasourceOfItsRegistry()
    {
        var offenders = library.Registries.SelectMany(r =>
        {
            var used = r.Datasources.SelectMany(d => SqlAnalysis.Parameters(d.Command))
                .ToHashSet(StringComparer.Ordinal);

            return r.Parameters.Where(p => !used.Contains(p.Token)).Select(p => r.Name + " / " + p.Name);
        }).ToList();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void EveryTokenInACommandIsADeclaredParameterOrTheContextIdOfACaseContextRegistry()
    {
        var offenders = library.Registries.SelectMany(r =>
        {
            var declared = r.Parameters.Select(p => p.Token).ToHashSet(StringComparer.Ordinal);

            return r.Datasources.SelectMany(d => SqlAnalysis.Parameters(d.Command)
                .Where(t => !declared.Contains(t) && !(t == "Id" && r.ContextKindId == 2))
                .Select(t => d.Display + " @" + t));
        }).ToList();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void EveryParameterHasAKnownTypeAndADefaultThatParsesAsThatType()
    {
        var offenders = library.Parameters
            .Select(p => (Parameter: p, Parses: p.DataTypeId switch
            {
                1 => !string.IsNullOrWhiteSpace(p.DefaultValue),
                2 or 4 or 5 => int.TryParse(p.DefaultValue, System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out _),
                3 => double.TryParse(p.DefaultValue, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out _),
                _ => false
            }))
            .Where(w => !w.Parses || w.Parameter.Required is not (0 or 1))
            .Select(w => w.Parameter.Name + " type " + w.Parameter.DataTypeId + " default " + w.Parameter.DefaultValue)
            .ToList();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void EveryRegistryDatasourceAndParameterCarriesAnEnglishDescriptionOfAtMostFiveHundredCharacters()
    {
        List<string> offenders =
        [
            .. library.Registries.Where(r => Bad(r.Description)).Select(r => r.Key),
            .. library.Datasources.Where(d => Bad(d.Description)).Select(d => d.Key),
            .. library.Parameters.Where(p => Bad(p.Description)).Select(p => p.Key)
        ];

        offenders.Should().BeEmpty();
    }

    private static bool Bad(string? description)
    {
        return string.IsNullOrWhiteSpace(description) || description.Length > 500 || description != description.Trim();
    }

    [Fact]
    public void EveryRegistryThatDeclaresAFromDeclaresAToAndTheWindowIsNotInverted()
    {
        var offenders = library.Registries
            .Select(r => (Registry: r, From: r.Parameters.SingleOrDefault(p => p.Name == "From"),
                To: r.Parameters.SingleOrDefault(p => p.Name == "To")))
            .Where(w => w.From is not null || w.To is not null)
            .Where(w => w.From is null || w.To is null || w.From.DataTypeId != 4 || w.To.DataTypeId != 4 ||
                        !(int.Parse(w.From.DefaultValue!) > int.Parse(w.To.DefaultValue!) &&
                          int.Parse(w.To.DefaultValue!) >= 0))
            .Select(w => w.Registry.Name)
            .ToList();

        offenders.Should().BeEmpty();
    }
}