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
using Jube.Dto.Repository.AskJoobyBenchmarkInstance;

namespace Jube.Service.Charts
{
    public static class AskJoobyBenchmarkChartRenderer
    {
        public const string EmptyMessage = ChartEmptyState.Message;
        public const int MaximumRuns = 20;

        public static string PassRateByArea(IReadOnlyList<AskJoobyBenchmarkInstanceSummaryRowDto> areas,
            ChartStyleMode styleMode = ChartStyleMode.External, string? id = null)
        {
            const string title = "Pass rate by capability area";
            var rows = areas.Where(w => w.AreaId is not null).OrderBy(o => o.AreaId).ToList();

            if (rows.Count == 0)
            {
                return ExhaustiveChartRenderer.Empty(title, "Capability area", "Pass rate", styleMode: styleMode,
                    id: id);
            }

            return Chart.Column()
                .Title(title)
                .Subtitle("Share of asks that passed, errored asks excluded")
                .XAxisTitle("Capability area")
                .YAxisTitle("Pass rate")
                .Size(1000, 460)
                .Legend(LegendPosition.None)
                .Categories(rows.Select(r => AreaName(r.AreaId!.Value)))
                .Series("Pass rate", rows.Select(r => r.PassRate))
                .StyleMode(styleMode).Id(id)
                .Render();
        }

        public static string ComparePassRate(IReadOnlyList<AskJoobyBenchmarkInstanceComparisonRowDto> runs,
            ChartStyleMode styleMode = ChartStyleMode.External, string? id = null)
        {
            const string title = "Pass rate by model";
            var rows = runs.Take(MaximumRuns).ToList();

            if (rows.Count == 0)
            {
                return ExhaustiveChartRenderer.Empty(title, "Pass rate", "Model", styleMode: styleMode, id: id);
            }

            return Chart.Bar()
                .Title(title)
                .Subtitle("Share of asks that passed, errored asks excluded")
                .XAxisTitle("Model")
                .YAxisTitle("Pass rate")
                .Size(900, Math.Max(320, 60 + rows.Count * 36))
                .Legend(LegendPosition.None)
                .Categories(rows.Select(r =>
                    string.IsNullOrWhiteSpace(r.ProfileName) ? r.Model ?? string.Empty : r.ProfileName))
                .Series("Pass rate", rows.Select(r => r.PassRate))
                .StyleMode(styleMode).Id(id)
                .Render();
        }

        public static string CompareViability(IReadOnlyList<AskJoobyBenchmarkInstanceComparisonRowDto> runs,
            ChartStyleMode styleMode = ChartStyleMode.External, string? id = null)
        {
            const string title = "Capability relative to the baseline";
            var rows = runs.Where(w => w.Viability?.Score is not null).Take(MaximumRuns).ToList();

            if (rows.Count == 0)
            {
                return ExhaustiveChartRenderer.Empty(title, "Score", "Model", styleMode: styleMode, id: id);
            }

            return Chart.Bar()
                .Title(title)
                .Subtitle("The baseline run is 100; zero when a blocking compatibility probe failed")
                .XAxisTitle("Model")
                .YAxisTitle("Score")
                .Size(900, Math.Max(320, 60 + rows.Count * 36))
                .Legend(LegendPosition.None)
                .Categories(rows.Select(r =>
                    string.IsNullOrWhiteSpace(r.ProfileName) ? r.Model ?? string.Empty : r.ProfileName))
                .Series("Score", rows.Select(r => r.Viability!.Score!.Value))
                .StyleMode(styleMode).Id(id)
                .Render();
        }

        private static string AreaName(int areaId)
        {
            return Enum.IsDefined(typeof(AskJoobyCapabilityArea), areaId)
                ? ((AskJoobyCapabilityArea)areaId).ToString()
                : areaId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}