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

using System.Globalization;
using Jube.Charting;
using Jube.Charting.Core.Models;
using Jube.Resources;
using Jube.Service.Charts.Models;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Charts
{
    public static class BacktestChartRenderer
    {
        public const int MaximumTags = 30;
        public const int MaximumTagNameLength = 60;

        public static string Funnel(BacktestChartFigures figures, IStringLocalizer? strings = null)
        {
            Validate(figures);

            return Chart.Funnel().ExternalStyles()
                .Title(T(strings, BacktestChartResources.FunnelTitle, "From archive to firing"))
                .Subtitle(T(strings, BacktestChartResources.FunnelSubtitle,
                    "Transactions read, kept by the filter and fired on by the rule"))
                .Size(640, 260)
                .Theme(Theme(figures))
                .Stage(T(strings, BacktestChartResources.StageRead, "Read"), figures.Scanned)
                .Stage(T(strings, BacktestChartResources.StageKept, "Kept by the filter"), figures.Evaluated)
                .Stage(T(strings, BacktestChartResources.StageFired, "Fired"), figures.Fired)
                .Render();
        }

        public static string Confusion(BacktestChartFigures figures, IStringLocalizer? strings = null)
        {
            Validate(figures);

            if (!figures.ClassDefined)
            {
                throw new ArgumentException("A confusion matrix needs a definition of what is positive.");
            }

            return Chart.ConfusionMatrix().ExternalStyles()
                .Title(T(strings, BacktestChartResources.ConfusionTitle, "Confusion matrix"))
                .Subtitle(T(strings, BacktestChartResources.ConfusionSubtitle,
                    "What the rule did against what the transaction was"))
                .XAxisTitle(T(strings, BacktestChartResources.FiredQuestion, "Fired?"))
                .YAxisTitle(T(strings, BacktestChartResources.PositiveQuestion, "Positive?"))
                .Size(480, 360)
                .Theme(Theme(figures))
                .Binary(figures.TrueNegatives, figures.FalsePositives, figures.FalseNegatives, figures.TruePositives,
                    T(strings, BacktestChartResources.No, "No"), T(strings, BacktestChartResources.Yes, "Yes"))
                .Render();
        }

        public static string Rates(BacktestChartFigures figures, IStringLocalizer? strings = null)
        {
            Validate(figures);

            var names = new List<string>();
            var values = new List<double>();

            if (figures.ClassDefined)
            {
                var precision = figures.TruePositives + figures.FalsePositives;
                var recall = figures.TruePositives + figures.FalseNegatives;
                var specificity = figures.TrueNegatives + figures.FalsePositives;

                Add(T(strings, BacktestChartResources.Precision, "Precision"), figures.TruePositives, precision);
                Add(T(strings, BacktestChartResources.Recall, "Recall"), figures.TruePositives, recall);

                var denominator = 2 * figures.TruePositives + figures.FalsePositives + figures.FalseNegatives;

                Add("F1", 2 * figures.TruePositives, denominator);
                Add(T(strings, BacktestChartResources.Specificity, "Specificity"), figures.TrueNegatives, specificity);
                Add(T(strings, BacktestChartResources.PositiveRate, "Positive rate"), figures.Positives,
                    figures.Evaluated);
            }

            Add(T(strings, BacktestChartResources.FiredRate, "Fired rate"), figures.Fired, figures.Evaluated);

            return Chart.Bar().ExternalStyles()
                .Title(T(strings, BacktestChartResources.RatesTitle, "Rates"))
                .Subtitle(T(strings, BacktestChartResources.RatesSubtitle,
                    "Precision, recall and the share of transactions fired on and positive"))
                .Size(640, 300)
                .Theme(Theme(figures))
                .Legend(LegendPosition.None)
                .Horizontal()
                .YAxisTitle(T(strings, BacktestChartResources.Percent, "Percent"))
                .ValueFormat(value => value.ToString("0.0", CultureInfo.CurrentCulture) + "%")
                .Categories(names)
                .Series(T(strings, BacktestChartResources.Rate, "Rate"), values)
                .Render();

            void Add(string name, long numerator, long denominator)
            {
                names.Add(name);
                values.Add(denominator > 0 ? 100.0 * numerator / denominator : 0);
            }
        }

        public static string Tags(BacktestChartFigures figures, IStringLocalizer? strings = null)
        {
            Validate(figures);

            var tags = figures.Tags.OrderByDescending(tag => tag.Count).Take(MaximumTags).ToList();

            if (tags.Count == 0)
            {
                throw new ArgumentException("There are no tags to chart.");
            }

            return Chart.Bar().ExternalStyles()
                .Title(T(strings, BacktestChartResources.TagsTitle, "Tags on the evaluated transactions"))
                .Size(640, Math.Max(220, 60 + tags.Count * 26))
                .Theme(Theme(figures))
                .Legend(LegendPosition.None)
                .Horizontal()
                .YAxisTitle(T(strings, BacktestChartResources.Transactions, "Transactions"))
                .Categories(tags.Select(tag => (tag.Name ?? string.Empty).Length > MaximumTagNameLength
                    ? (tag.Name ?? string.Empty)[..MaximumTagNameLength]
                    : tag.Name ?? string.Empty))
                .Series(T(strings, BacktestChartResources.Transactions, "Transactions"),
                    tags.Select(tag => (double)tag.Count))
                .Render();
        }

        private static string T(IStringLocalizer? strings, string key, string english, params object[] arguments) =>
            ChartText.Of(strings, key, english, arguments);

        private static ThemeMode Theme(BacktestChartFigures figures)
        {
            return figures.Dark ? ThemeMode.Dark : ThemeMode.Light;
        }

        private static void Validate(BacktestChartFigures figures)
        {
            ArgumentNullException.ThrowIfNull(figures);

            var counts = new[]
            {
                figures.Scanned, figures.Evaluated, figures.Fired, figures.Positives, figures.TruePositives,
                figures.FalsePositives, figures.FalseNegatives, figures.TrueNegatives
            };

            if (counts.Any(count => count < 0) || figures.Evaluated > figures.Scanned ||
                figures.Fired > figures.Evaluated || figures.Tags is null ||
                figures.Tags.Count > 1000 || figures.Tags.Any(tag => tag is not { Name: not null, Count: >= 0 }))
            {
                throw new ArgumentException("The backtest figures are not consistent.");
            }
        }
    }
}