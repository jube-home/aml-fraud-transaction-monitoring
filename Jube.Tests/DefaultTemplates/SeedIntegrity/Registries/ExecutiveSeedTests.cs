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

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Registries;

[Trait("Category", "Unit")]
public sealed class ExecutiveSeedTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [Fact]
    public void AuditReadinessEveryRowOfTheTemplateIsFedByAColumnAndNoRatioIsUnguarded()
    {
        var d = library.Datasource("Executive: Audit Readiness", "Readiness checks");

        SqlAnalysis.UnguardedDivisions(d.Command).Should().BeEmpty();
        SqlAnalysis.Outer(d.Command).Aliases.Should().NotBeEmpty();
    }

    [Fact]
    public void BoardOverviewHealthStripRatiosAreGuardedAndTheEfficiencyScorecardUsesBothCostParameters()
    {
        var strip = library.Datasource("Executive: Board Compliance Overview", "Health strip").Command;

        SqlAnalysis.UnguardedDivisions(strip).Should().BeEmpty();

        var scorecard = library.Datasource("Executive: Board Compliance Overview", "Efficiency scorecard").Command;

        scorecard.Should().Contain("@Minutes_Per_Case").And.Contain("@Analyst_Hourly_Cost");
        scorecard.Should().Contain("pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)");
    }

    [Fact]
    public void DetectionTilesTakeNoPayloadParameterAndTheFalsePositiveTileUsesThreeWindowsEndingNow()
    {
        var registry = library.Registry("Executive: Detection Effectiveness and Geography");

        registry.Parameters.Select(p => p.Name).Should().Equal("From", "To");

        library.Datasource(registry.Name,
                "False-positive rate by rule over 30, 90 and 365 days").Command
            .Should().Contain("interval '30 days'").And.Contain("interval '90 days'").And
            .Contain("interval '365 days'");
    }

    [Fact]
    public void GovernanceBacktestsIsThePinnedJsonExceptionAndMakerCheckerComparesMakerWithApprover()
    {
        library.Datasource("Executive: Rule and Model Governance", "Backtests").Command.Should().Contain("\"Result\"");

        library.Datasource("Executive: Rule and Model Governance", "Maker-checker integrity").Command
            .Should().Contain("CreatedUser").And.Contain("EntityApproval");
    }

    [Fact]
    public void SlaTargetsComeFromTheWorkflowAndANullTargetIsNeverCountedAsMissed()
    {
        var registry = library.Registry("Executive: SLA and Bottlenecks");
        var commands = registry.Datasources.Where(d => d.Command.Contains("Target", StringComparison.Ordinal)).ToList();

        commands.Should().NotBeEmpty();

        commands.Where(d => Regex.IsMatch(d.Command, @"(resolution|first_view|ownership)_target\s*(<|>|<=|>=)") ||
                            Regex.IsMatch(d.Command, """
                                                     "(Resolution|FirstView|Ownership)TargetMinutes"\s*(<|>|<=|>=)
                                                     """))
            .Where(d => !d.Command.Contains("IS NOT NULL", StringComparison.Ordinal) &&
                        !d.Command.Contains("NULLIF", StringComparison.Ordinal) &&
                        !d.Command.Contains("coalesce", StringComparison.OrdinalIgnoreCase))
            .Select(d => d.Display).Should().BeEmpty();
    }
}