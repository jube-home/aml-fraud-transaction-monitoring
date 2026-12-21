/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Linq;
using FluentAssertions;
using Jube.Data.Query.GetModelMonitoringThresholdsQuery;
using Jube.Data.Query.GetModelSignalAnalysisQuery;
using Jube.Service.Query.ModelGovernance;
using Xunit;

namespace Jube.Test.Service.Query.ModelGovernance
{
    [Trait("Category", "Unit")]
    public sealed class SignalAnalysisTests
    {
        private static readonly Guid scoreGuid = Guid.NewGuid();

        private static GetModelSignalAnalysisQueryDto Row(short source, string name, string? month, string? tag,
            int observed, int fired, int held = 0, int declined = 0, int untagged = 0) =>
            new()
            {
                SourceId = source, Name = name, Month = month, Tag = tag, Observed = observed, Fired = fired,
                Held = held, Declined = declined, Untagged = untagged
            };

        private static GetModelMonitoringThresholdsQueryDto Score(double? threshold) =>
            new()
            {
                SourceId = 1, KindId = 2, ModelGuid = scoreGuid, ScoreName = "FraudScore",
                MonitoringThreshold = threshold
            };

        private static readonly int[] singleZero = [0];

        private static readonly GetModelSignalAnalysisQueryDto[] counted =
        [
            Row(0, "", null, null, 100, 100, 9, 2, 80),
            Row(0, "", "2026-11", null, 60, 60, 5, 1, 50),
            Row(0, "", "2026-10", null, 40, 40, 4, 1, 30),
            Row(0, "", null, "Fraud", 100, 12),
            Row(5, "Velocity", null, null, 100, 20, 6, 1, 8),
            Row(5, "Velocity", "2026-11", null, 60, 15, 4, 1, 6),
            Row(5, "Velocity", null, "Fraud", 100, 7),
            Row(5, "Velocity", null, "Verified", 100, 5),
            Row(5, "Velocity", "2026-11", "Fraud", 60, 4),
            Row(5, "Retired", null, null, 100, 3),
            Row(1, "FraudScore", null, null, 50, 10, 2, 0, 1),
            Row(1, "FraudScore", null, "Fraud", 50, 9)
        ];

        [Fact]
        public void EveryTagIsItsOwnColumnWithTheModelsVocabularyFirstAndOtherTagsFoundAfter()
        {
            var analysis = SignalAnalysis.Build(90, DateTime.UtcNow, ["Verified", null, "Unused"], ["Velocity"], [],
                counted);

            analysis.Tags.Should().Equal("Verified", "Unused", "Fraud");
            analysis.Rows.Single(r => r is { Name: "Velocity", Month: "" }).TagCounts.Should().Equal(5, 0, 7);
            analysis.Rows.Single(r => r is { Name: "Velocity", Month: "2026-11" }).TagCounts.Should().Equal(0, 0, 4);
        }

        [Fact]
        public void ARuleIsSetAgainstEveryTransactionForThePeriodAndThenEachMonthNewestFirst()
        {
            var analysis = SignalAnalysis.Build(90, DateTime.UtcNow, [], ["Velocity", "Quiet"], [], counted);

            analysis.Rows.Where(r => r.Name == "Velocity").Select(r => (r.Month, r.Transactions, r.Observed, r.Fired))
                .Should().Equal(("", 100, 100, 20), ("2026-11", 60, 60, 15), ("2026-10", 40, 40, 0));
            analysis.Rows.Single(r => r is { Name: "Velocity", Month: "" }).Should()
                .Match<Jube.Dto.Query.ModelGovernance.ModelGovernanceSignalRowDto>(r =>
                    r.Held == 6 && r.Declined == 1 && r.Untagged == 8 && r.Threshold == null && r.ModelGuid == null);
            analysis.Rows.Single(r => r is { Name: "Quiet", Month: "" }).Fired.Should().Be(0);
        }

        [Fact]
        public void ARuleThatFiredInThePeriodButIsNoLongerActiveIsStillShown()
        {
            var analysis = SignalAnalysis.Build(90, DateTime.UtcNow, [], ["Velocity"], [], counted);

            analysis.Rows.Where(r => r is { SourceId: 5, Month: "" }).Select(r => r.Name)
                .Should().Equal("Velocity", "Retired");
        }

        [Theory]
        [InlineData(0.8, 0.8)]
        [InlineData(null, 0.5)]
        public void AScoreIsSetAgainstTheTransactionsThatCarryItAndShowsItsThresholdOrTheDefault(double? stored,
            double shown)
        {
            var analysis = SignalAnalysis.Build(90, DateTime.UtcNow, [], [], [Score(stored)], counted);
            var score = analysis.Rows.Single(r => r is { SourceId: 1, Month: "" });

            (score.Transactions, score.Observed, score.Fired, score.Threshold, score.ModelKindId, score.ModelGuid)
                .Should().Be((100, 50, 10, shown, 2, scoreGuid));
            analysis.Rows.Single(r => r is { SourceId: 1, Month: "2026-11" }).Observed.Should().Be(0);
        }

        [Fact]
        public void TheFirstRowIsAllTransactionsAndAModelWithNoneStillHasItsRulesAndScores()
        {
            var empty = SignalAnalysis.Build(30, DateTime.UtcNow, ["Fraud"], ["Velocity"], [Score(null)], []);

            empty.Rows.Select(r => (r.SourceId, r.Name, r.Month, r.Fired)).Should().Equal(
                (0, "", "", 0), (5, "Velocity", "", 0), (1, "FraudScore", "", 0));
            empty.Rows.Should().OnlyContain(r => r.TagCounts.SequenceEqual(singleZero));
            SignalAnalysis.Build(90, DateTime.UtcNow, [], [], [], counted).Rows[0].Should()
                .Match<Jube.Dto.Query.ModelGovernance.ModelGovernanceSignalRowDto>(r =>
                    r.SourceId == 0 && r.Transactions == 100 && r.Held == 9 && r.Declined == 2);
        }
    }
}