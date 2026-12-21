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

using Jube.Charting;
using Jube.Charting.Core.Models;
using Jube.Dto.Options;
using Jube.Dto.Query.ModelGovernance;
using Jube.Resources;
using Jube.Service.Exceptions.Query.Charts;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Charts
{
    public static class ModelSignalChartRenderer
    {
        public static string Render(ModelGovernanceSignalAnalysisDto analysis, int sourceId, string? name, bool dark,
            IStringLocalizer? strings = null)
        {
            ArgumentNullException.ThrowIfNull(analysis);

            var months = analysis.Rows
                .Where(r => r.SourceId == sourceId && r.Name == (name ?? string.Empty) && r.Month.Length > 0)
                .OrderBy(r => r.Month, StringComparer.Ordinal).ToList();

            if (months.Count == 0 || months.All(m => m.Fired == 0))
            {
                throw new NothingToChartException(ChartText.Of(strings, ModelGovernanceResources.SignalChartNothing,
                    "Nothing fired in this period."));
            }

            var fired = sourceId switch
            {
                0 => ChartText.Of(strings, ModelGovernanceResources.SignalChartTransactions, "Transactions"),
                (int)ModelDriftSource.ActivationRule => ChartText.Of(strings,
                    ModelGovernanceResources.SignalChartActivated, "Activated"),
                _ => ChartText.Of(strings, ModelGovernanceResources.SignalChartBreached, "Breached threshold")
            };

            var chart = Chart.Bar().ExternalStyles()
                .Title(string.IsNullOrEmpty(name)
                    ? ChartText.Of(strings, ModelGovernanceResources.SignalChartAllTitle, "All transactions by month")
                    : ChartText.Of(strings, ModelGovernanceResources.SignalChartTitle, "{0} by month", name))
                .Subtitle(ChartText.Of(strings, ModelGovernanceResources.SignalChartSubtitle,
                    "Transactions it fired on, and how many of those carry each tag"))
                .XAxisTitle(ChartText.Of(strings, ModelGovernanceResources.SignalChartMonth, "Month"))
                .YAxisTitle(ChartText.Of(strings, ModelGovernanceResources.SignalChartTransactions, "Transactions"))
                .Size(760, 360)
                .Theme(dark ? ThemeMode.Dark : ThemeMode.Light)
                .Categories(months.Select(m => m.Month))
                .Series(fired, months.Select(m => (double)m.Fired));

            for (var i = 0; i < analysis.Tags.Count; i++)
            {
                var index = i;

                if (months.Any(m => m.TagCounts[index] > 0))
                {
                    chart.Series(analysis.Tags[index], months.Select(m => (double)m.TagCounts[index]));
                }
            }

            return chart.Render();
        }
    }
}