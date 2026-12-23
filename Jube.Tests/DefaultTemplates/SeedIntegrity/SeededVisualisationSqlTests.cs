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
using Jube.Data.Reporting;
using Jube.Service.DynamicSql;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Unit")]
public sealed class SeededVisualisationSqlTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    private static readonly Regex bareNow = new(@"now\(\)(?!\s+at\s+time\s+zone\s+'utc')",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex clockWords =
        new(@"\b(CURRENT_DATE|CURRENT_TIMESTAMP|LOCALTIMESTAMP|LOCALTIME|CURRENT_TIME)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly string[] singleRow =
    [
        "Case: Workflow Dashboard / Case at a glance",
        "Case: Workflow Dashboard / Time in the status and what escalates it",
        "Case: Workflow Dashboard / Queue position",
        "Case: Workflow Dashboard / Rule that opened the case"
    ];

    private static readonly string[] boundedGrids =
    [
    ];

    [Fact]
    public void EverySeriesIsTheOutputColumnOfTheOuterSelectInTheSameOrder()
    {
        var offenders = library.Datasources
            .Select(d => (Datasource: d, Outer: SqlAnalysis.Outer(d.Command)))
            .Where(w => !w.Outer.HasStar)
            .Select(w => (w.Datasource, Aliases: w.Outer.Aliases.Select(a => a ?? "?").ToList()))
            .Where(w => !w.Aliases.SequenceEqual(w.Datasource.Series.OrderBy(s => s.Ordinal).Select(s => s.Name)))
            .Select(w => w.Datasource.Display + " select [" + string.Join("|", w.Aliases) + "] series [" +
                         string.Join("|", w.Datasource.Series.Select(s => s.Name)) + "]")
            .ToList();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void NoOuterSelectListContainsAStar()
    {
        library.Datasources.Where(d => SqlAnalysis.Outer(d.Command).HasStar).Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void EveryCommandParsesAsASingleSelect()
    {
        var offenders = new List<string>();

        foreach (var d in library.Datasources)
        {
            try
            {
                PostgresSqlValidator.AssertSelectOnly(SqlAnalysis.PositionalForm(d.Command), false, true);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                offenders.Add(d.Display + ": " + e.Message);
            }
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void EveryTableReferencedIsRegisteredForDynamicSqlAndNeverANeverChartableTable()
    {
        var registered = DynamicSqlTableAccess.RegisteredTables.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var allowed = DynamicSqlTableAccess.BuildVisualisationAllowedTables("Administrator", _ => true);
        var offenders = new List<string>();

        foreach (var d in library.Datasources)
        {
            foreach (var table in PostgresSqlValidator.CollectTableReferences(SqlAnalysis.PositionalForm(d.Command))
                         .Distinct())
            {
                if (!registered.Contains(table))
                {
                    offenders.Add(d.Display + " unregistered " + table);
                }
                else if (!allowed.ContainsKey(table))
                {
                    offenders.Add(d.Display + " never chartable " + table);
                }
            }
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void EveryCommandSurvivesTheTenantRewriteAndKeepsItsNamedParameters()
    {
        var allowed = DynamicSqlTableAccess.BuildVisualisationAllowedTables("Administrator", _ => true);
        var offenders = new List<string>();

        foreach (var d in library.Datasources)
        {
            try
            {
                var rewritten =
                    PostgresSqlValidator.RewriteTableReferencesPreservingNamedParameters(d.Command, allowed);

                PostgresSqlValidator.AssertSelectOnly(SqlAnalysis.PositionalForm(rewritten), false, true);

                offenders.AddRange(SqlAnalysis.Parameters(d.Command)
                    .Where(n => !rewritten.Contains("@" + n, StringComparison.Ordinal))
                    .Select(name => d.Display + " lost @" + name));
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                offenders.Add(d.Display + ": " + e.Message);
            }
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void NoCommandUsesPositionalTokensOrFunctionsTheValidatorRefuses()
    {
        library.Datasources.Where(d => Regex.IsMatch(SqlAnalysis.StripLiterals(d.Command), @"\$\d") ||
                                       Regex.IsMatch(d.Command, @"\b(format|lpad|repeat)\s*\(",
                                           RegexOptions.IgnoreCase))
            .Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void EveryCommandThatCanReturnManyRowsHasAnOrderByInItsOuterQuery()
    {
        library.Datasources.Where(d => !SqlAnalysis.Outer(d.Command).HasOrderBy && !singleRow.Contains(d.Display))
            .Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void EveryGridOnlyTileIsBoundedByALimitOrIsAPinnedRegister()
    {
        library.Datasources.Where(d => d.DisplayKindId is null && !SqlAnalysis.Outer(d.Command).HasLimit &&
                                       !boundedGrids.Contains(d.Display)).Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void EveryClockReadIsUtcAndNoSessionZoneClockIsUsed()
    {
        library.Datasources.Where(d =>
                bareNow.IsMatch(d.Command) || clockWords.IsMatch(SqlAnalysis.StripLiterals(d.Command)))
            .Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void NoCommandReadsAColumnThatCarriesFileBytesOrACredential()
    {
        var forbidden = new[] { "\"Object\"", "\"Bytes\"", "\"EncryptedBytes\"", "\"Password\"", "\"Content\"" };

        library.Datasources.Where(d => forbidden.Any(f => d.Command.Contains(f, StringComparison.Ordinal)))
            .Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void NoCommandHardWiresATenantAnIdOrAGuid()
    {
        library.Datasources.Where(d => Regex.IsMatch(d.Command, "\"TenantRegistryId\"\\s*=\\s*\\d") ||
                                       Regex.IsMatch(d.Command, "\"Id\"\\s*=\\s*\\d") ||
                                       Regex.IsMatch(d.Command,
                                           "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}"))
            .Select(d => d.Display).Should().BeEmpty();
    }
}