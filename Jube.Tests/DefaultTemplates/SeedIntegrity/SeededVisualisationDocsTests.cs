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
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;
using System.IO;
using Jube.Test.Infrastructure;
using Jube.Test.Security.PenTest;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Unit")]
public sealed partial class SeededVisualisationDocsTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    private static readonly string[] quotedNames =
    [
        "| Value Field", "| Country Field", "AmountEUR", "BillingCountry", "ACC-S0042", "StructuringTuned",
        "RapidVelocity"
    ];

    [GeneratedRegex(@"^(Case|Archive|Entity|Sanction|Exhaustive|Graph|Visualisation|Advanced|Export|Preservation)")]
    private static partial Regex LibraryArea();

    private static readonly string[] userPages =
    [
        "Configuration/Visualisations/ReportLibrary/index.md",
        "Configuration/Visualisations/ExecutiveDashboards/index.md",
        "Configuration/Visualisations/CaseWorkflowDashboard/index.md"
    ];

    private static readonly string[] droppedNames =
    [
        "Fields shown by the workflow", "Confirmed cases by country", "Breakdown by a payload field",
        "Value by a payload field", "Amount distribution", "Transactions by country", "Alert rate by country",
        "Value alerted by rule", "Below the line: just under the threshold", "Near misses by day",
        "Largest transactions", "Confirmed value by typology and country"
    ];

    private static string Docs(params string[] parts)
    {
        return Path.Combine([PenTestPaths.RepositoryRoot, "docs", .. parts]);
    }

    private static string AllUserText()
    {
        return string.Join("\n", userPages.Select(p => File.ReadAllText(Docs(p.Split('/')))));
    }

    [Fact]
    public void EveryDatasourceNameInTheUserDocsTablesExistsInTheSeedSource()
    {
        var known = library.Datasources.Select(d => d.Name).ToHashSet(StringComparer.Ordinal);

        var offenders = userPages
            .SelectMany(page => File.ReadAllLines(Docs(page.Split('/')))
                .Where(l => l.StartsWith("| ", StringComparison.Ordinal))
                .Select(line => (Page: page, Cells: line.Split('|', StringSplitOptions.TrimEntries)))
                .Where(w => w.Cells.Length > 4 && !w.Cells[1].StartsWith('-') && w.Cells[3].Length > 0 &&
                            LibraryArea().IsMatch(w.Cells[3]) &&
                            !known.Contains(w.Cells[1]) && !known.Contains(w.Cells[1].Replace("''", "'")))
                .Select(w => w.Page + ": " + w.Cells[1]))
            .ToList();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void EveryRegistryOfTheSeedSourceHasASectionInTheUserDocs()
    {
        var text = AllUserText();

        library.Registries.Where(r => !text.Contains(r.Name, StringComparison.Ordinal)).Select(r => r.Name).Should()
            .BeEmpty();
    }

    [Fact]
    public void NoUserDocNamesADroppedOrRenamedTile()
    {
        var text = AllUserText();

        droppedNames.Where(n => Regex.IsMatch(text, @"\|\s*" + Regex.Escape(n) + @"\s*\|")).Should().BeEmpty();
    }

    [Fact]
    public void NoUserDocQuotesAPayloadFieldParameterOrAnExampleDefault()
    {
        var text = AllUserText();

        quotedNames
            .Where(n => text.Contains(n, StringComparison.Ordinal)).Should().BeEmpty();
    }

    [Fact]
    public void TheInventoryTableOnTheTestingPageIsTheOneGeneratedFromTheSource()
    {
        var path = Docs("Developers", "Testing", "DefaultTemplatesSeedIntegrity.md");
        var text = File.ReadAllText(path);
        var generated = SeededInventory.Render(library);
        var start = text.IndexOf(SeededInventory.Start, StringComparison.Ordinal);
        var end = text.IndexOf(SeededInventory.End, StringComparison.Ordinal);

        if (Environment.GetEnvironmentVariable("JUBE_REGENERATE_SEED_INVENTORY") == "1" && start >= 0 && end > start)
        {
            text = text[..(start + SeededInventory.Start.Length)] + "\n\n" + generated + "\n\n" + text[end..];
            File.WriteAllText(path, text);
            start = text.IndexOf(SeededInventory.Start, StringComparison.Ordinal);
            end = text.IndexOf(SeededInventory.End, StringComparison.Ordinal);
        }

        start.Should().BeGreaterThan(-1);
        end.Should().BeGreaterThan(start);

        MarkdownText.Unpadded(text[(start + SeededInventory.Start.Length)..end].Trim()).Should()
            .Be(MarkdownText.Unpadded(generated.Trim()));
    }
}