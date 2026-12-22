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
public sealed class SeededVisualisationCounterTenancyTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    private static readonly HashSet<string> tenantAnchors = new(StringComparer.Ordinal)
    {
        "EntityAnalysisModel", "VisualisationRegistry"
    };

    [Fact]
    public void EveryCounterTableADefaultTileReadsIsTiedToATenantOwnedModelOrReportSoATenantSeesOnlyItsOwnCounters()
    {
        var untied = library.Datasources
            .SelectMany(d => UntiedCounterReferences(d.Command).Select(r => d.Display + " / " + r))
            .ToList();

        untied.Should().BeEmpty(
            "a counter, warning, log or run table holds the rows of every tenant, and a default tile must reach " +
            "it only through a join or an EXISTS on \"EntityAnalysisModel\" or \"VisualisationRegistry\", which " +
            "the visualisation runtime scopes to the caller's tenant: " + string.Join(", ", untied));
    }

    [Fact]
    public void TheDefaultLibraryReadsCounterTablesSoTheTenancyTestHasTeeth()
    {
        var read = library.Datasources.SelectMany(d => tableReference.Matches(d.Command))
            .Select(m => m.Groups[1].Value).Where(t => counterTable.IsMatch(t)).ToHashSet(StringComparer.Ordinal);

        read.Should().Contain([
            "EntityAnalysisModelProcessingCounter", "EntityAnalysisModelActivationRuleCounterHistory",
            "ArchiverWarning", "VisualisationRegistryDatasourceExecutionLog", "Export"
        ]);
    }

    [Fact]
    public void ACounterTableReadWithoutATenantAnchorIsReportedAndOneTiedThroughARuleToTheModelIsNot()
    {
        UntiedCounterReferences("SELECT count(*) FROM \"EntityAnalysisModelProcessingCounter\" c")
            .Should().ContainSingle();

        UntiedCounterReferences(
                "SELECT count(*) FROM \"EntityAnalysisModelActivationRuleCounterHistory\" h " +
                "JOIN \"EntityAnalysisModelActivationRule\" r " +
                "ON r.\"Id\" = h.\"EntityAnalysisModelActivationRuleId\" " +
                "JOIN \"EntityAnalysisModel\" m ON m.\"Id\" = r.\"EntityAnalysisModelId\"")
            .Should().BeEmpty();

        UntiedCounterReferences(
                "SELECT count(*) FROM \"Export\" e WHERE EXISTS (SELECT 1 FROM \"EntityAnalysisModel\" em " +
                "WHERE em.\"TenantRegistryId\" = e.\"TenantRegistryId\")")
            .Should().BeEmpty();
    }

    private static List<string> UntiedCounterReferences(string command)
    {
        var references = tableReference.Matches(command)
            .Select(m => (Table: m.Groups[1].Value, Alias: m.Groups[2].Value)).ToList();
        var tablesByAlias = references.GroupBy(r => r.Alias, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(r => r.Table).ToHashSet(StringComparer.Ordinal),
                StringComparer.Ordinal);
        var neighbours = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        foreach (Match match in equality.Matches(command))
        {
            Link(neighbours, match.Groups[1].Value, match.Groups[2].Value);
            Link(neighbours, match.Groups[2].Value, match.Groups[1].Value);
        }

        return
        [
            .. references.Where(r => counterTable.IsMatch(r.Table))
                .Where(r => !ReachesAnchor(r.Alias, tablesByAlias, neighbours))
                .Select(r => $"{r.Table} {r.Alias}")
        ];
    }

    private static bool ReachesAnchor(string alias, Dictionary<string, HashSet<string>> tablesByAlias,
        Dictionary<string, HashSet<string>> neighbours)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal) { alias };
        var pending = new Stack<string>([alias]);

        while (pending.Count > 0)
        {
            var current = pending.Pop();

            if (tablesByAlias.TryGetValue(current, out var tables) && tables.Overlaps(tenantAnchors))
            {
                return true;
            }

            foreach (var next in neighbours.GetValueOrDefault(current, []).Where(seen.Add))
            {
                pending.Push(next);
            }
        }

        return false;
    }

    private static void Link(Dictionary<string, HashSet<string>> neighbours, string from, string to)
    {
        if (!neighbours.TryGetValue(from, out var set))
        {
            set = new HashSet<string>(StringComparer.Ordinal);
            neighbours[from] = set;
        }

        set.Add(to);
    }

    private static readonly Regex counterTable = new(
        "(?<!Ttl)Counter(?!Version)|Warning$|ExecutionLog$|QueueBalance$|NodeStatusEntry$|SynchronisationSchedule$|" +
        "ReprocessingRuleInstance$|^Export$|^Import$|^PreservationSnapshot$|^PreservationDiff$");

    private static readonly Regex tableReference =
        new("""(?:FROM|JOIN)\s+"(\w+)"\s+(?:AS\s+)?(\w+)""", RegexOptions.IgnoreCase);

    private static readonly Regex equality = new(
        """
        (\w+)\."\w+"\s*=\s*(\w+)\."\w+"
        """);
}