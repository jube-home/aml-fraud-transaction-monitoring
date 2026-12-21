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

using System.Linq;
using FluentAssertions;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Xunit;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Registries;

[Trait("Category", "Unit")]
public sealed class RulesSeedTests
{
    private static readonly SeededLibrary library = SeededVisualisationSource.Load();

    [Fact]
    public void HitRateIsActivationOverEvaluationFromCounterHistoryWithANullGuard()
    {
        var command = library.Datasource("Rules: Activation Rule Performance", "Hit rate by rule").Command;

        command.Should().Contain("ActivationCounter").And.Contain("EvaluationCounter").And.Contain("NULLIF");
    }

    [Fact]
    public void PrecisionIsConfirmedOverClosedUsingTheWorkflowOutcomes()
    {
        var command = library.Datasource("Rules: Outcomes and Precision", "Precision by rule").Command;

        command.Should().Contain("\"OutcomeId\" = 1").And.Contain("count(*) FILTER (WHERE cs.confirmed)");
    }

    [Fact]
    public void TheSurvivingTileListsOfTheFourRulesRegistriesArePinned()
    {
        library.Registry("Rules: Activation Rule Performance").Datasources.Select(d => d.Name).Should().Equal(
            "Activations and hit rate by day", "Hit rate by rule", "Hit rate by rule and week",
            "Alerts by rule and day",
            "Prevailing rule against all firings", "Response elevation by rule", "Alerts by weekday and hour",
            "Entities with the most alerts", "Rules that did not fire", "Rule league table");

        library.Registry("Rules: Outcomes and Precision").Datasources.Select(d => d.Name).Should().Equal(
            "Precision by rule", "Close reasons by rule", "Cases opened and closed by rule",
            "Median days to close by rule",
            "Analyst hours spent on false positives by rule", "Confirmed value by rule",
            "Precision by month for one rule",
            "Cumulative gains by response elevation", "Outcomes by rule");

        library.Registry("Rules: Shadow and Tuning Evidence").Datasources.Select(d => d.Name).Should().Equal(
            "Shadow matches by day", "Shadow rules against live rules", "Shadow matches on entities later confirmed",
            "Backtest register", "Backtest precision and recall for one rule",
            "Above the line: alert outcomes by rule");

        library.Registry("Rules: Gateway and Sampling").Datasources.Select(d => d.Name).Should().Equal(
            "Gateway rule inventory", "Gateway evaluations and matches by day", "Sample executions");
    }
}