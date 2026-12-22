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

using System.Globalization;
using Jube.Charting;
using Jube.Charting.Core.Models;
using Jube.Dto.Options;
using Jube.Dto.Query.CaseKeyJournal;
using Jube.Resources;
using Jube.Service.Exceptions.Query.Charts;
using Jube.Service.Query.CaseKeyJournal;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Charts
{
    public static class CaseKeyJournalTransactionChartRenderer
    {
        public const int MaximumItems = 15;

        public static string Render(CaseKeyJournalTransactionChart kind, CaseKeyJournalAdaptationDto adaptation,
            bool dark,
            IStringLocalizer? strings = null)
        {
            ArgumentNullException.ThrowIfNull(adaptation);

            var theme = dark ? ThemeMode.Dark : ThemeMode.Light;

            return kind switch
            {
                CaseKeyJournalTransactionChart.Contribution => Contribution(adaptation, theme, strings),
                CaseKeyJournalTransactionChart.Calibration => Calibration(adaptation, theme, strings),
                CaseKeyJournalTransactionChart.Gauge => Gauge(adaptation, theme, strings),
                CaseKeyJournalTransactionChart.Drivers => Drivers(adaptation, theme, strings),
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "That chart is not available.")
            };
        }

        public static string Label(CaseKeyJournalContributionItemDto item) =>
            item.HumanLabel ?? item.Name ?? string.Empty;

        private static string T(IStringLocalizer? strings, string key, string english, params object[] arguments) =>
            ChartText.Of(strings, key, english, arguments);

        private static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        private static string BaseSubtitle(IStringLocalizer? strings, double baseValue, string? space) =>
            T(strings, CaseKeyJournalChartResources.BaseSubtitle, "From the base value of {0}", Number(baseValue)) +
            (space is not null ? T(strings, CaseKeyJournalChartResources.InSpace, " in {0}", space) : string.Empty);

        private static string Contribution(CaseKeyJournalAdaptationDto adaptation, ThemeMode theme,
            IStringLocalizer? strings)
        {
            var contribution = adaptation.Contribution;
            var items = (contribution?.Items ?? [])
                .Where(item => item is { Hidden: false, Signed: not null } && !string.IsNullOrEmpty(Label(item)))
                .OrderByDescending(item => Math.Abs(item.Signed!.Value)).Take(MaximumItems).ToList();

            if (contribution is null || items.Count == 0)
            {
                throw new NothingToChartException("There is no contribution to chart.");
            }

            var hidden = contribution.HiddenItems > 0
                ? T(strings, CaseKeyJournalChartResources.HiddenInputs, "; {0} inputs hidden", contribution.HiddenItems)
                : string.Empty;

            if (contribution is not { Exact: true, BaseValue: { } baseValue })
            {
                return Chart.Bar().ExternalStyles()
                    .Title(T(strings, CaseKeyJournalChartResources.ContributionPushed, "{0}: what pushed the score",
                        adaptation.Name))
                    .Subtitle(T(strings, CaseKeyJournalChartResources.RelativeContributions, "Relative contributions") +
                              (contribution.Method is { } method
                                  ? T(strings, CaseKeyJournalChartResources.ByMethod, " by {0}", method)
                                  : string.Empty) +
                              T(strings, CaseKeyJournalChartResources.NotAdditive, ", not additive") + hidden)
                    .Size(720, 120 + (double)items.Count * 36)
                    .Theme(theme)
                    .Legend(LegendPosition.None)
                    .Horizontal()
                    .ValueFormat(value => value.ToString("0.###", CultureInfo.InvariantCulture))
                    .Categories(items.Select(Label))
                    .Series(T(strings, CaseKeyJournalChartResources.Contribution, "Contribution"),
                        items.Select(item => item.Signed!.Value))
                    .Render();
            }

            var builder = Chart.Waterfall().ExternalStyles()
                .Title(T(strings, CaseKeyJournalChartResources.ContributionMoved, "{0}: what moved the score",
                    adaptation.Name))
                .Subtitle(BaseSubtitle(strings, baseValue, contribution.Space) + hidden)
                .Size(560, 40 + (double)34 * (items.Count + 2))
                .Theme(theme)
                .ValueFormat(value => value.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture))
                .Step(T(strings, CaseKeyJournalChartResources.BaseValue, "Base value"), baseValue);

            return items.Aggregate(builder, (current, item) => current.Step(Label(item), item.Signed!.Value)).Total(
                contribution.HiddenItems > 0
                    ? T(strings, CaseKeyJournalChartResources.VisibleInputs, "Visible inputs")
                    : T(strings, CaseKeyJournalChartResources.Score, "Score")).Render();
        }

        private static string Gauge(CaseKeyJournalAdaptationDto adaptation, ThemeMode theme, IStringLocalizer? strings)
        {
            if (adaptation.Value is not { } value)
            {
                throw new NothingToChartException("There is no score to chart.");
            }

            var band = JournalScoreBands.Of(adaptation);
            var threshold = adaptation.Result?.Threshold;
            var thresholdText = threshold.HasValue
                ? T(strings, CaseKeyJournalChartResources.GaugeThreshold, "threshold {0}", Number(threshold.Value))
                : T(strings, CaseKeyJournalChartResources.GaugeNoThreshold, "no threshold declared");

            return Chart.Bullet().ExternalStyles()
                .Title(adaptation.HumanLabel ?? adaptation.Name)
                .Subtitle(band is { } named
                    ? T(strings, CaseKeyJournalChartResources.GaugeCalibrated, "Calibrated probability {0} · {1} · {2}",
                        Number(value),
                        JournalScoreBands.Word(named), thresholdText)
                    : T(strings, CaseKeyJournalChartResources.GaugeScore, "Score {0} (not a probability) · {1}",
                        Number(value), thresholdText))
                .Size(520, 120)
                .Theme(theme)
                .Thick()
                .ValueFormat(item => item.ToString("0.##", CultureInfo.InvariantCulture))
                .Item(adaptation.Name, value, threshold,
                    band is null ? null : [0.25, 0.5, 0.75, 1.0])
                .Render();
        }

        private static string Drivers(CaseKeyJournalAdaptationDto adaptation, ThemeMode theme,
            IStringLocalizer? strings)
        {
            var contribution = adaptation.Contribution;
            var (drivers, other) = JournalActivationCards.DriversOf(adaptation);

            if (contribution is null || drivers.Count == 0)
            {
                throw new NothingToChartException("There is no contribution to chart.");
            }

            var hidden = contribution.HiddenItems > 0
                ? T(strings, CaseKeyJournalChartResources.HiddenInputs, "; {0} inputs hidden", contribution.HiddenItems)
                : string.Empty;

            if (contribution is not { Exact: true, BaseValue: { } baseValue })
            {
                return Chart.Bar().ExternalStyles()
                    .Title(T(strings, CaseKeyJournalChartResources.DriversPushed, "What pushed {0}",
                        adaptation.HumanLabel ?? adaptation.Name))
                    .Subtitle(T(strings, CaseKeyJournalChartResources.RelativeNotAdditive,
                        "Relative contributions, not additive") + hidden)
                    .Size(520, 100 + (double)drivers.Count * 34)
                    .Theme(theme)
                    .Legend(LegendPosition.None)
                    .Horizontal()
                    .ValueFormat(item => item.ToString("0.###", CultureInfo.InvariantCulture))
                    .Categories(drivers.Select(driver => driver.Label))
                    .Series(T(strings, CaseKeyJournalChartResources.Contribution, "Contribution"),
                        drivers.Select(driver => driver.Signed))
                    .Render();
            }

            var builder = Chart.Waterfall().ExternalStyles()
                .Title(T(strings, CaseKeyJournalChartResources.DriversMoved, "What moved {0}",
                    adaptation.HumanLabel ?? adaptation.Name))
                .Subtitle(BaseSubtitle(strings, baseValue, contribution.Space) + hidden)
                .Size(520, 40 + (double)30 * (drivers.Count + 3))
                .Theme(theme)
                .ValueFormat(item => item.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture))
                .Step(T(strings, CaseKeyJournalChartResources.BaseValue, "Base value"), baseValue);

            builder = drivers.Aggregate(builder, (current, driver) => current.Step(driver.Label, driver.Signed));

            if (other <= 0)
            {
                return Finish();
            }

            var rest = contribution.Items.Where(item => item is { Hidden: false, Signed: not null }).Sum(item =>
                item.Signed!.Value) - drivers.Sum(driver => driver.Signed);

            builder = builder.Step(T(strings, CaseKeyJournalChartResources.OtherInputs, "{0} other inputs", other),
                rest);

            return Finish();

            string Finish()
            {
                return builder.Total(contribution.HiddenItems > 0
                    ? T(strings, CaseKeyJournalChartResources.VisibleInputs, "Visible inputs")
                    : T(strings, CaseKeyJournalChartResources.Score, "Score")).Render();
            }
        }

        private static string Calibration(CaseKeyJournalAdaptationDto adaptation, ThemeMode theme,
            IStringLocalizer? strings)
        {
            var bands = (adaptation.Calibration?.Bands ?? [])
                .Where(band => band is { Expected: not null, Observed: not null }).ToList();

            if (bands.Count == 0)
            {
                throw new NothingToChartException("There is no calibration to chart.");
            }

            var total = bands.Sum(band => band.Count ?? 0);
            double? error = total > 0
                ? bands.Sum(band => (band.Count ?? 0) * Math.Abs(band.Expected!.Value - band.Observed!.Value)) / total
                : null;

            return Chart.Calibration().ExternalStyles()
                .Title(T(strings, CaseKeyJournalChartResources.CalibrationTitle, "{0}: did the score mean what it said",
                    adaptation.Name))
                .Subtitle(adaptation.Calibration!.Sample is { } sample
                    ? T(strings, CaseKeyJournalChartResources.CalibrationValidated, "Validated on {0} cases", sample)
                    : T(strings, CaseKeyJournalChartResources.CalibrationExpected, "Expected against observed"))
                .Size(560, 460)
                .Theme(theme)
                .Curve(adaptation.Name, bands.Select(band => band.Expected!.Value),
                    bands.Select(band => band.Observed!.Value), bands.Select(band => (double)(band.Count ?? 0)),
                    null, error)
                .Render();
        }
    }
}