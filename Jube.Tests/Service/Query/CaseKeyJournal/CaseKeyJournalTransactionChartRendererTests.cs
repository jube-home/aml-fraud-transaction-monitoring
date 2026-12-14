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
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Dto.Query.CaseKeyJournal;
using Jube.Service.Charts;
using Jube.Service.Exceptions.Query.Charts;
using Xunit;

namespace Jube.Test.Service.Query.CaseKeyJournal
{
    [Trait("Category", "Unit")]
    public sealed class CaseKeyJournalTransactionChartRendererTests
    {
        private static CaseKeyJournalAdaptationDto Adaptation(bool exact, int hidden = 0)
        {
            List<CaseKeyJournalContributionItemDto> items =
            [
                new() { Name = "Amount", Weight = 2.2, Signed = 2.2 },
                new() { Name = "Volume", HumanLabel = "Cash volume", Weight = 0.5, Direction = -1, Signed = -0.5 },
                new() { Name = "Age", Weight = 0.1, Signed = 0.1 },
                .. Enumerable.Range(0, hidden).Select(_ => new CaseKeyJournalContributionItemDto { Hidden = true })
            ];

            return new CaseKeyJournalAdaptationDto
            {
                SourceId = (int)JournalAdaptationSource.Exhaustive,
                Name = "StructNet",
                Value = 0.9,
                Contribution = new CaseKeyJournalContributionDto
                {
                    Space = "LogOdds", Method = "TreePathContribution", Exact = exact,
                    BaseValue = exact ? -3.18 : null, Items = items, HiddenItems = hidden
                },
                Calibration = new CaseKeyJournalCalibrationDto
                {
                    Sample = 212,
                    Bands =
                    [
                        new CaseKeyJournalCalibrationBandDto { Expected = 0.2, Observed = 0.18, Count = 100 },
                        new CaseKeyJournalCalibrationBandDto { Expected = 0.8, Observed = 0.7, Count = 112 }
                    ]
                }
            };
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ContributionsDrawAsAWaterfallWhenExactAndAsBarsWhenRelative(bool exact)
        {
            var svg = CaseKeyJournalTransactionChartRenderer.Render(CaseKeyJournalTransactionChart.Contribution,
                Adaptation(exact), false);

            svg.Should().StartWith("<svg");
            svg.Should().Contain("Cash volume");
            svg.Should().Contain(exact ? "what moved the score" : "what pushed the score");
        }

        [Fact]
        public void HiddenInputsAreNeverDrawnAndTheChartSaysHowManyWereHidden()
        {
            var svg = CaseKeyJournalTransactionChartRenderer.Render(CaseKeyJournalTransactionChart.Contribution,
                Adaptation(true, hidden: 2), true);

            svg.Should().Contain("2 inputs hidden");
            svg.Should().Contain("Visible inputs");
        }

        [Fact]
        public void OnlyTheLargestFifteenInputsAreDrawn()
        {
            var adaptation = Adaptation(false);

            adaptation.Contribution!.Items =
            [
                .. Enumerable.Range(1, 40).Select(i => new CaseKeyJournalContributionItemDto
                {
                    Name = $"Input{i:00}", Signed = i
                })
            ];

            var svg = CaseKeyJournalTransactionChartRenderer.Render(CaseKeyJournalTransactionChart.Contribution,
                adaptation, false);

            svg.Should().Contain("Input40");
            svg.Should().NotContain("Input20");
        }

        [Fact]
        public void CalibrationDrawsTheReliabilityCurveInBothThemes()
        {
            var adaptation = Adaptation(true);

            CaseKeyJournalTransactionChartRenderer.Render(CaseKeyJournalTransactionChart.Calibration, adaptation,
                false).Should().StartWith("<svg");
            CaseKeyJournalTransactionChartRenderer.Render(CaseKeyJournalTransactionChart.Calibration, adaptation,
                true).Should().StartWith("<svg");
        }

        [Theory]
        [InlineData(CaseKeyJournalTransactionChart.Contribution)]
        [InlineData(CaseKeyJournalTransactionChart.Calibration)]
        [InlineData(CaseKeyJournalTransactionChart.Gauge)]
        [InlineData(CaseKeyJournalTransactionChart.Drivers)]
        public void WithNothingToDrawTheChartSaysSo(CaseKeyJournalTransactionChart kind)
        {
            var act = () => CaseKeyJournalTransactionChartRenderer.Render(kind,
                new CaseKeyJournalAdaptationDto { Name = "None" }, false);

            act.Should().Throw<NothingToChartException>().WithMessage("There is no * to chart.");
        }

        [Fact]
        public void TheGaugeNamesTheModelAndSaysProbabilityOnlyWhenTheScoreIsCalibrated()
        {
            var calibrated = Adaptation(true);

            calibrated.Calibration!.Calibrated = true;
            calibrated.Calibration.Space = "Probability";
            calibrated.Result = new CaseKeyJournalAdaptationResultDto { Threshold = 0.8, Activated = true };

            var svg = CaseKeyJournalTransactionChartRenderer.Render(CaseKeyJournalTransactionChart.Gauge, calibrated,
                false);

            svg.Should().StartWith("<svg").And.Contain("StructNet").And.Contain("Calibrated probability")
                .And.Contain("Very likely").And.Contain("threshold 0.8");

            var plain = Adaptation(true);

            CaseKeyJournalTransactionChartRenderer.Render(CaseKeyJournalTransactionChart.Gauge, plain, true)
                .Should().Contain("not a probability").And.NotContain("Calibrated probability");
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void TheDriversChartKeepsTheNegativeInputAndGroupsTheRest(bool exact)
        {
            var adaptation = Adaptation(exact);

            adaptation.Contribution!.Items.AddRange(Enumerable.Range(1, 6).Select(i =>
                new CaseKeyJournalContributionItemDto { Name = $"Extra{i}", Signed = 0.01 * i }));

            var svg = CaseKeyJournalTransactionChartRenderer.Render(CaseKeyJournalTransactionChart.Drivers,
                adaptation, false);

            svg.Should().StartWith("<svg").And.Contain("Cash volume").And.Contain("Amount");
            svg.Should().NotContain("Extra1");

            if (exact)
            {
                svg.Should().Contain("other inputs");
            }
        }

        [Fact]
        public void AHiddenInputIsNeverDrawnEvenIfSomethingLeftAFigureOnIt()
        {
            var adaptation = Adaptation(false);

            adaptation.Contribution!.Items.Add(new CaseKeyJournalContributionItemDto
            {
                Hidden = true, Name = "LeakedName", Signed = 99
            });

            CaseKeyJournalTransactionChartRenderer.Render(CaseKeyJournalTransactionChart.Contribution, adaptation,
                false).Should().NotContain("LeakedName");
        }

        [Fact]
        public void AContributionOfOnlyHiddenInputsHasNothingToDraw()
        {
            var adaptation = new CaseKeyJournalAdaptationDto
            {
                Name = "Hidden",
                Contribution = new CaseKeyJournalContributionDto
                {
                    Items = [new CaseKeyJournalContributionItemDto { Hidden = true }], HiddenItems = 1
                }
            };

            var act = () => CaseKeyJournalTransactionChartRenderer.Render(
                CaseKeyJournalTransactionChart.Contribution, adaptation, false);

            act.Should().Throw<ArgumentException>();
        }
    }
}