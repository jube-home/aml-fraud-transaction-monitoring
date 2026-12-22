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

// ReSharper disable NotAccessedPositionalProperty.Global

using Jube.Charting;
using Jube.Charting.Core.Models;
using Jube.Charting.Exceptions;
using Jube.Dto.Payload;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Charts
{
    public static class StatisticsBoxPlotChartRenderer
    {
        public const int MaximumOutliers = 200;

        public static string Render(StatisticsChartRequest? request, IStringLocalizer? strings = null)
        {
            var statistics = request?.Statistics;

            if (request?.Title == null || statistics == null)
            {
                throw new ArgumentException("The chart needs a title and statistics.");
            }

            var outliers = statistics.Outliers ?? [];

            if (statistics.Count < 1 || !Ordered(statistics) || outliers.Count > MaximumOutliers ||
                !outliers.All(double.IsFinite))
            {
                throw new ArgumentException("The statistics need rows, finite quartiles and whiskers in order and " +
                                            "no more than " + MaximumOutliers + " finite outliers.");
            }

            var title = request.Title.Length > StatisticsHistogramChartRenderer.MaximumTitleLength
                ? request.Title[..StatisticsHistogramChartRenderer.MaximumTitleLength]
                : request.Title;

            var unit = string.IsNullOrWhiteSpace(request.Unit) ? string.Empty : " (" + request.Unit.Trim() + ")";

            try
            {
                return Chart.BoxPlot().ExternalStyles()
                    .Title(title)
                    .Subtitle(Text(strings, StatisticsChartResources.BoxPlotSubtitle,
                        "Quartiles, whiskers and outliers"))
                    .YAxisTitle(Text(strings, StatisticsChartResources.ValueAxis, "Value") + unit)
                    .Size(320, 320)
                    .Legend(LegendPosition.None)
                    .Theme(request.Dark ? ThemeMode.Dark : ThemeMode.Light)
                    .Box(Text(strings, StatisticsChartResources.RowsAxis, "Rows"), statistics.LowerWhisker,
                        statistics.FirstQuartile, statistics.Median, statistics.ThirdQuartile,
                        statistics.UpperWhisker, outliers,
                        string.IsNullOrWhiteSpace(request.Colour) ? null : request.Colour)
                    .Render();
            }
            catch (ChartSpecificationException e)
            {
                throw new ArgumentException(e.Message, e);
            }
        }

        private static string Text(IStringLocalizer? strings, string key, string fallback)
        {
            var found = strings?[key];

            return found == null || found.ResourceNotFound || string.IsNullOrWhiteSpace(found.Value)
                ? fallback
                : found.Value;
        }

        private static bool Ordered(ColumnStatistics statistics)
        {
            double[] values =
            [
                statistics.LowerWhisker, statistics.FirstQuartile, statistics.Median, statistics.ThirdQuartile,
                statistics.UpperWhisker
            ];

            return values.All(double.IsFinite) && values.SequenceEqual(values.Order());
        }
    }
}