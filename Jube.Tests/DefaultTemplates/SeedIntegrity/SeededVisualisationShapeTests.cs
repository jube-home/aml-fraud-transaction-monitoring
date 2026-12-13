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
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;
using Jube.Dto.Options;
using Jube.Migrations.Branches.VueVapor.Helpers;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Unit")]
public sealed partial class SeededVisualisationShapeTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [GeneratedRegex("^(Executive|Rules|Monitoring|Cases|Screening|Configuration|Models|Network|Platform|Case): ")]
    private static partial Regex Prefix();

    [GeneratedRegex("[A-Za-z0-9]+")]
    private static partial Regex AlphanumericRun();

    [Fact]
    public void RegistryNamesAreUniqueNonEmptyShortAndCarryTheGroupingPrefix()
    {
        var names = library.Registries.Select(r => r.Name).ToList();

        names.GroupBy(n => n, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key)
            .Should().BeEmpty();

        names.Where(n => string.IsNullOrWhiteSpace(n) || n.Length > 255 || !Prefix().IsMatch(n)).Should().BeEmpty();
    }

    [Fact]
    public void DatasourceNamesAreUniqueWithinTheirRegistryAndTrimmed()
    {
        var offenders = library.Registries.SelectMany(r => r.Datasources
            .GroupBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => r.Name + " / " + g.Key)).ToList();

        offenders.AddRange(library.Datasources.Where(d => d.Name.Length == 0 || d.Name != d.Name.Trim())
            .Select(d => d.Display));

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void ParameterNamesAreUniqueWithinTheirRegistryEvenAfterSpacesBecomeUnderscores()
    {
        var offenders = library.Registries.SelectMany(r => r.Parameters
            .GroupBy(p => p.Token, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => r.Name + " / " + g.Key)).ToList();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void DatasourcePrioritiesAreDistinctAndPositiveWithinEachRegistry()
    {
        var offenders = library.Registries.SelectMany(r => r.Datasources.GroupBy(d => d.Priority)
            .Where(g => g.Count() > 1 || g.Key <= 0).Select(g => r.Name + " priority " + g.Key)).ToList();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void RegistryGridsAreTwelveColumnsWithPositiveSizesAndExactlyOneCaseContextRegistry()
    {
        library.Registries.Where(r => r.Columns != 12 || r.ColumnWidth <= 0 || r.RowHeight <= 0 ||
                                      r.ContextKindId is not (1 or 2)).Select(r => r.Name).Should().BeEmpty();

        library.Registries.Where(r => r.ContextKindId == 2).Select(r => r.Name).Should()
            .Equal("Case: Workflow Dashboard");
    }

    [Fact]
    public void NoTileIsWiderThanItsGridOrHasNoHeight()
    {
        library.Registries.SelectMany(r =>
                r.Datasources.Where(d => d.ColumnSpan < 1 || d.ColumnSpan > r.Columns || d.RowSpan < 1))
            .Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void EveryDisplayKindIsNullOrADefinedKind()
    {
        library.Datasources.Where(d => d.DisplayKindId.HasValue &&
                                       !Enum.IsDefined(typeof(DatasourceDisplayKind), d.DisplayKindId.Value))
            .Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void EveryTileWithoutAChartKindDrawsAGrid()
    {
        library.Datasources.Where(d => d.DisplayKindId is null && d.IncludeGrid != 1).Select(d => d.Display).Should()
            .BeEmpty();
    }

    [Fact]
    public void TemplateTextExistsExactlyOnTemplateKindTiles()
    {
        const int template = (int)DatasourceDisplayKind.Template;

        library.Datasources.Where(d => d.DisplayKindId == template != !string.IsNullOrWhiteSpace(d.TemplateText))
            .Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void TemplateKeysAreUniqueAcrossTheLibraryFollowTheNamingRuleAndStartWithTheirParent()
    {
        List<string> offenders =
        [
            .. library.Registries.Where(r => r.Key != RegistryKey(r.Name)).Select(r => "registry key " + r.Key),
            .. library.Registries.SelectMany(r => r.Datasources.Where(d => d.Key != r.Key + "." + Pascal(d.Name)))
                .Select(d => "datasource key " + d.Key),
            .. library.Registries.SelectMany(r => r.Parameters.Where(p => p.Key != r.Key + "." + Pascal(p.Name)))
                .Select(p => "parameter key " + p.Key)
        ];

        var all = library.Registries.Select(r => r.Key)
            .Concat(library.Datasources.Select(d => d.Key))
            .Concat(library.Parameters.Select(p => p.Key)).ToList();

        offenders.AddRange(all.GroupBy(k => k, StringComparer.Ordinal).Where(g => g.Count() > 1)
            .Select(g => "repeated " + g.Key));
        offenders.AddRange(all.Where(k => k.Length is > 200 or 0).Select(k => "length " + k));

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void EveryTemplateGuidIsTheMd5OfItsTableAndKeyWrittenAsALiteral()
    {
        List<string> offenders =
        [
            .. library.Registries.Where(r => r.Guid != TemplateGuid("DefaultVisualisationRegistry", r.Key))
                .Select(r => "registry " + r.Key),
            .. library.Datasources.Where(d => d.Guid != TemplateGuid("DefaultVisualisationRegistryDatasource", d.Key))
                .Select(d => "datasource " + d.Key),
            .. library.Parameters.Where(p => p.Guid != TemplateGuid("DefaultVisualisationRegistryParameter", p.Key))
                .Select(p => "parameter " + p.Key)
        ];

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void SeriesOrdinalsRunFromOneWithoutGapOrRepeat()
    {
        library.Datasources.Where(d =>
                !d.Series.Select(s => s.Ordinal).SequenceEqual(Enumerable.Range(1, d.Series.Count)))
            .Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void SeriesRolesAreDefinedAndRoleOrderIsPresentExactlyWhenARoleIs()
    {
        var offenders = library.Datasources.SelectMany(d => d.Series.Where(s =>
            (s.RoleId.HasValue && !Enum.IsDefined(typeof(DatasourceChartRole), s.RoleId.Value)) ||
            s.RoleId.HasValue != s.RoleOrder.HasValue).Select(s => d.Display + " / " + s.Name)).ToList();

        offenders.AddRange(library.Datasources.SelectMany(d => d.Series.Where(s => s.RoleId.HasValue)
            .GroupBy(s => s.RoleId)
            .Where(g => !g.Select(s => s.RoleOrder!.Value).OrderBy(o => o)
                .SequenceEqual(Enumerable.Range(1, g.Count())))
            .Select(g => d.Display + " role " + g.Key)));

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void SeriesDataTypesAreDefined()
    {
        library.Datasources.SelectMany(d => d.Series.Where(s => !Enum.IsDefined(typeof(SeriesDataType), s.DataTypeId))
            .Select(s => d.Display + " / " + s.Name)).Should().BeEmpty();
    }

    [Fact]
    public void EveryTemplateRowIsWrittenByAdministratorAndLive()
    {
        List<string> offenders =
        [
            .. library.Registries.Where(r => r.CreatedUser != "Administrator" || r.Deleted != 0)
                .Select(r => r.Name),
            .. library.Datasources.Where(d => d.CreatedUser != "Administrator" || d.Deleted != 0)
                .Select(d => d.Display),
            .. library.Parameters.Where(p => p.CreatedUser != "Administrator" || p.Deleted != 0)
                .Select(p => p.Name)
        ];

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void RegistrySortOrderRunsFromOneWithoutGapOrRepeat()
    {
        library.Registries.Select(r => r.SortOrder).Should().Equal(Enumerable.Range(1, library.Registries.Count));
    }

    [Fact]
    public void TheProvisionSeedIsGuardedByItsOwnSeedKeyAndByTheLatchOfTheTenant()
    {
        var text = SeedScript.Read(SeededVisualisationSource.ProvisionSeed);
        const string key = "jube-seed:Seed:" + SeededVisualisationSource.ProvisionSeed;

        text.Should().Contain($"IF pg_temp.seed_skip('{key}') THEN");
        text.Should().Contain($"SELECT pg_temp.seed_done('{key}');");
        text.Should().Contain("l.\"DefaultAreaId\" = 1 AND l.\"Deleted\" = 0");
        text.Should()
            .Contain("pg_temp.default_visualisation_provision(v_tenant, 'Administrator', v_role, '{}'::jsonb, 0)");

        SeededVisualisationSource.AllSeedNames()
            .Count(n => SeedScript.Read(n).Contains(key, StringComparison.Ordinal)).Should().Be(1);
    }

    private static string Pascal(string text)
    {
        return string.Concat(AlphanumericRun().Matches(text)
            .Select(m => char.ToUpperInvariant(m.Value[0]) + m.Value[1..]));
    }

    private static string RegistryKey(string name)
    {
        var parts = name.Split(':', 2);

        return Pascal(parts[0]) + "." + Pascal(parts[1]);
    }

    private static Guid TemplateGuid(string table, string key)
    {
        return Guid.Parse(Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes($"jube-default:{table}:{key}"))));
    }
}