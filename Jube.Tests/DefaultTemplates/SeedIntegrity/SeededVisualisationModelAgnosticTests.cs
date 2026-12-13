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
using Jube.Data.Naming;
using Jube.Data.Seeding;
using Jube.Data.Reporting;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Unit")]
public sealed partial class SeededVisualisationModelAgnosticTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [GeneratedRegex("""(?:"Json"|\.json\b)(?<tail>(?:\s*(?:->>?|#>>?|@>|\?)\s*(?:'[^']*'|@\w+|\w+))*)""")]
    private static partial Regex JsonPathWithAnyTail();

    [GeneratedRegex("""(?:"Json"|\.json\b)(?<tail>(?:\s*->>?\s*'[^']*')+)""")]
    private static partial Regex JsonPathWithKeyedTail();

    [GeneratedRegex(@"->>?\s*'([^']*)'")]
    private static partial Regex ArrowKey();

    [GeneratedRegex(@"^\s+AS\s+json\b")]
    private static partial Regex AliasedAsJson();

    [GeneratedRegex(@"jsonb?_path|json_extract_path|jsonb_set|jsonb_build", RegexOptions.IgnoreCase)]
    private static partial Regex JsonPathFunction();

    [GeneratedRegex("""\b\w+\."Key"\s*=\s*@|"Key"\s*=\s*@""", RegexOptions.IgnoreCase)]
    private static partial Regex KeyComparedToParameter();

    [GeneratedRegex("Example(CustomerCaseManagement|CaseVolumeEntry|GeoCoded)")]
    private static partial Regex ExampleTableName();

    [GeneratedRegex("payload field|by country|Amount distribution", RegexOptions.IgnoreCase)]
    private static partial Regex PayloadFieldTileName();

    private static readonly HashSet<string> engineSections = new(StringComparer.Ordinal)
    {
        "activation", "shadowActivation", "sanction", "tag", "ttlCounter", "responseElevation",
        "prevailingEntityAnalysisModelActivationRuleName"
    };

    private static readonly HashSet<string> collections = new(StringComparer.Ordinal)
    {
        "activation", "shadowActivation", "sanction", "tag", "ttlCounter"
    };

    private static readonly HashSet<string> fixedMembers = new(StringComparer.Ordinal) { "value" };

    private static readonly string[] backtestResultTiles =
    [
        "Executive: Rule and Model Governance / Backtests",
        "Rules: Shadow and Tuning Evidence / Backtest register",
        "Rules: Shadow and Tuning Evidence / Backtest precision and recall for one rule"
    ];

    private static readonly string[] fixedFamilies =
    [
        "Case", "CaseCreationWarning", "CaseEvent", "CaseNote", "CaseSuppression", "CaseWorkflow", "CaseWorkflowAction",
        "CaseWorkflowStatus", "Archive", "ArchiveKey", "ArchiveTag", "ArchiverStagePerformanceCounter",
        "ArchiverWarning",
        "ActivationWatcher", "EntityApproval", "Export", "Import", "PreservationDiff", "PreservationSnapshot",
        "VisualisationRegistry", "VisualisationRegistryDatasource", "VisualisationRegistryDatasourceExecutionLog",
        "GraphCommunity", "GraphEdge", "GraphNode", "GraphPattern", "SanctionEntry", "SanctionEntryImport",
        "SanctionEntryRejection", "SanctionEntrySource", "SanctionStopToken"
    ];

    private static readonly string[] fixedPrefixes =
    [
        "EntityAnalysisModel", "Exhaustive", "AdvancedAnalytics"
    ];

    private static IEnumerable<(SeededDatasource Datasource, string Text)> AllText()
    {
        foreach (var d in library.Datasources)
        {
            yield return (d, d.Command);

            if (d.TemplateText is not null)
            {
                yield return (d, d.TemplateText);
            }

            yield return (d, d.Name);
        }
    }

    [Fact]
    public void NoCommandReadsJsonExceptThroughTheFixedEngineSections()
    {
        var offenders = new List<string>();

        foreach (var d in library.Datasources)
        {
            var stripped = d.Command;

            foreach (Match m in JsonPathWithAnyTail().Matches(stripped))
            {
                var keys = ArrowKey().Matches(m.Groups["tail"].Value).Select(k => k.Groups[1].Value).ToList();

                if (AliasedAsJson().IsMatch(stripped[(m.Index + m.Length)..]) && keys.Count == 0)
                {
                    continue;
                }

                if (keys.Count == 0 || !engineSections.Contains(keys[0]) || m.Groups["tail"].Value.Contains('#') ||
                    m.Groups["tail"].Value.Contains('@'))
                {
                    offenders.Add(d.Display + ": " + m.Value.Trim());
                }
            }

            if (JsonPathFunction().IsMatch(d.Command))
            {
                offenders.Add(d.Display + ": json path function");
            }

            if (d.Command.Contains("\"Result\"", StringComparison.Ordinal) && !backtestResultTiles.Contains(d.Display))
            {
                offenders.Add(d.Display + ": Result");
            }
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void ThePinnedBacktestResultExceptionIsExactlyThreeTiles()
    {
        library.Datasources.Where(d => d.Command.Contains("\"Result\"", StringComparison.Ordinal))
            .Select(d => d.Display)
            .Should().BeEquivalentTo(backtestResultTiles);
    }

    [Fact]
    public void NoCommandKeysOnAConfiguredNameInsideAJsonPath()
    {
        var offenders = new List<string>();

        foreach (var d in library.Datasources)
        {
            foreach (Match m in JsonPathWithKeyedTail().Matches(d.Command))
            {
                var keys = ArrowKey().Matches(m.Groups["tail"].Value).Select(k => k.Groups[1].Value).ToList();

                if (keys.Count > 1 && (collections.Contains(keys[0]) || !fixedMembers.Contains(keys[1])))
                {
                    offenders.Add(d.Display + ": " + m.Value.Trim());
                }
            }

            var ruleNames = ExampleModelNames.RuleNames.Concat(ExampleModelNames.DemonstrationRuleNames).Distinct();

            offenders.AddRange(ruleNames.Where(r => Regex.IsMatch(d.Command, "->>?\\s*'" + Regex.Escape(r) + "'"))
                .Select(r => d.Display + ": rule " + r));
        }

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void NoTextNamesAPayloadFieldOfTheExampleModel()
    {
        var fields = ExampleModelNames.PayloadFields;

        fields.Should().NotBeEmpty();

        var offenders = new List<string>();

        foreach (var (d, text) in AllText())
        {
            offenders.AddRange(fields
                .Select(f => (Field: f, Escaped: Regex.Escape(f)))
                .Where(w => Regex.IsMatch(text, "->>?\\s*'" + w.Escaped + "'") ||
                            text.Contains("$." + w.Field, StringComparison.Ordinal) ||
                            Regex.IsMatch(text, "\"Key\"\\s*=\\s*'" + w.Escaped + "'") ||
                            Regex.IsMatch(text, "Payload\\." + w.Escaped + "\\b"))
                .Select(w => d.Display + ": " + w.Field));
        }

        offenders.AddRange(library.Parameters.SelectMany(p => fields
            .Where(f => string.Equals(p.DefaultValue, f, StringComparison.Ordinal))
            .Select(f => "parameter default " + p.Name + ": " + f)));

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void NoParameterSelectsAPayloadFieldOrAThresholdOfAModel()
    {
        var forbidden = new[] { "Field", "Value Field", "Country Field", "Key", "Threshold", "Band Percent" };

        library.Parameters.Where(p => forbidden.Contains(p.Name, StringComparer.OrdinalIgnoreCase)).Select(p => p.Name)
            .Should().BeEmpty();

        library.Datasources.Where(d => KeyComparedToParameter().IsMatch(d.Command))
            .Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void NoCommandOrDefaultNamesARuleOfTheExampleModelOrTheDemonstration()
    {
        var names = ExampleModelNames.RuleNames.Concat(ExampleModelNames.DemonstrationRuleNames).Distinct().ToList();

        names.Should().Contain("RapidVelocity");

        var offenders = new List<string>();

        foreach (var (d, text) in AllText())
        {
            offenders.AddRange(names.Where(n => Regex.IsMatch(text, "\\b" + Regex.Escape(n) + "\\b"))
                .Select(n => d.Display + ": " + n));
        }

        offenders.AddRange(library.Parameters.Where(p => names.Contains(p.DefaultValue ?? string.Empty))
            .Select(p => "default " + p.Name));

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void NoCommandNamesTheExampleModelItsWorkflowOrItsGuid()
    {
        var needles = new[]
            { SeedAnchors.ExampleModelGuid, SeedAnchors.ExampleModelName, SeedAnchors.ExampleWorkflowName };

        AllText().Where(t => needles.Any(n => t.Text.Contains(n, StringComparison.OrdinalIgnoreCase)))
            .Select(t => t.Datasource.Display).Distinct().Should().BeEmpty();
    }

    [Fact]
    public void NoCommandReadsADemonstrationTable()
    {
        library.Datasources.Where(d => ExampleTableName().IsMatch(d.Command))
            .Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void RuleNameParametersDefaultToThePercentWildcardInAllThreeRegistries()
    {
        var rule = library.Registries
            .Select(r => (r.Name, Parameter: r.Parameters.SingleOrDefault(p => p.Name == "Rule_Name")))
            .Where(x => x.Parameter is not null).ToList();

        rule.Select(x => x.Name).Should().BeEquivalentTo("Rules: Activation Rule Performance",
            "Rules: Outcomes and Precision", "Rules: Shadow and Tuning Evidence");

        rule.Where(x => x.Parameter!.DefaultValue != "%").Select(x => x.Name).Should().BeEmpty();
    }

    [Fact]
    public void TheEntityKeyParameterHasAPlaceholderDefaultThatMatchesNoSeededKey()
    {
        var parameter = library.Registry("Monitoring: Entities").Parameters.Single(p => p.Name == "Key_Value");

        parameter.DefaultValue.Should().NotBe("ACC-S0042").And.Be("Enter an entity key");
    }

    [Fact]
    public void TheCaseIdParameterOfTheAnalystActivityDefaultsToZero()
    {
        library.Registry("Cases: Analyst Activity").Parameters.Single(p => p.Name == "Case_Id").DefaultValue.Should()
            .Be("0");
    }

    [Fact]
    public void EverySeededParameterNameIsStoredAsItsToken()
    {
        library.Registries.SelectMany(r => r.Parameters).Select(p => p.Name).Where(name => !TokenName.IsToken(name))
            .Should().BeEmpty();
    }

    [Fact]
    public void TheBusinessCostParametersSurviveTheRewriteAndAreUsed()
    {
        foreach (var name in new[] { "Analyst_Hourly_Cost", "Minutes_Per_Case", "Review_Interval_Days" })
        {
            var holders = library.Registries.Where(r => r.Parameters.Any(p => p.Name == name)).ToList();

            holders.Should().NotBeEmpty(name);

            holders.Should().OnlyContain(r =>
                (r.Parameters.Single(p => p.Name == name).DataTypeId == 2 ||
                 r.Parameters.Single(p => p.Name == name).DataTypeId == 3) &&
                r.Datasources.Any(d => SqlAnalysis.Parameters(d.Command).Contains(name)));
        }
    }

    [Fact]
    public void EveryTableTheLibraryReadsBelongsToAClassifiedFamilyOfFixedTables()
    {
        var offenders = library.Datasources.SelectMany(d => PostgresSqlValidator
            .CollectTableReferences(SqlAnalysis.PositionalForm(d.Command))
            .Distinct().Where(t => !fixedFamilies.Contains(t, StringComparer.OrdinalIgnoreCase) &&
                                   !fixedPrefixes.Any(p => t.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            .Select(t => d.Display + ": " + t)).ToList();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void TheOverlapAndRedundancyRegistryStaysBecauseItReadsOnlyTheEngineActivationSection()
    {
        var registry = library.Registry("Rules: Overlap and Redundancy");

        registry.Datasources.Should().HaveCount(5);

        registry.Datasources.Should()
            .OnlyContain(d => d.Command.Contains("\"Json\"->'activation'", StringComparison.Ordinal));
    }

    [Fact]
    public void RewrittenTilesAreRetitledAndNoTileStillClaimsAPayloadFieldOrACountry()
    {
        library.Datasource("Monitoring: Transaction Volumes", "Highest response elevations").Should().NotBeNull();
        library.Datasource("Executive: Detection Effectiveness and Geography", "Confirmed value by typology and month")
            .Should().NotBeNull();

        library.Registry("Monitoring: Transaction Volumes").Datasources.Select(d => d.Name).Should()
            .NotContain("Largest transactions");

        library.Datasources.Where(d => PayloadFieldTileName().IsMatch(d.Name))
            .Select(d => d.Display).Should().BeEmpty();
    }

    [Fact]
    public void TheDroppedPayloadTilesAreGone()
    {
        var dropped = new[]
        {
            "Case: Workflow Dashboard / Fields shown by the workflow",
            "Executive: Detection Effectiveness and Geography / Confirmed cases by country",
            "Monitoring: Transaction Volumes / Breakdown by a payload field",
            "Monitoring: Transaction Volumes / Value by a payload field",
            "Monitoring: Transaction Volumes / Amount distribution",
            "Monitoring: Transaction Volumes / Transactions by country",
            "Monitoring: Transaction Volumes / Alert rate by country",
            "Rules: Activation Rule Performance / Value alerted by rule",
            "Rules: Shadow and Tuning Evidence / Below the line: just under the threshold",
            "Rules: Shadow and Tuning Evidence / Near misses by day"
        };

        library.Datasources.Select(d => d.Display).Intersect(dropped).Should().BeEmpty();
    }
}