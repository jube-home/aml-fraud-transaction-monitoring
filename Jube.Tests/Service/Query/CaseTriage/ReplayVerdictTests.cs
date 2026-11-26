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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Query.CaseTriage;
using Xunit;

namespace Jube.Test.Service.Query.CaseTriage
{
    [Trait("Category", "Unit")]
    public sealed class ReplayVerdictTests
    {
        [Theory]
        [InlineData(1, 1, CaseAgentReplayVerdict.Agreed)]
        [InlineData(2, 2, CaseAgentReplayVerdict.Agreed)]
        [InlineData(1, 2, CaseAgentReplayVerdict.MissedRisk)]
        [InlineData(1, 0, CaseAgentReplayVerdict.MissedRisk)]
        [InlineData(2, 1, CaseAgentReplayVerdict.OverEscalated)]
        [InlineData(2, 0, CaseAgentReplayVerdict.Inconclusive)]
        [InlineData(1, null, CaseAgentReplayVerdict.Unusable)]
        [InlineData(2, null, CaseAgentReplayVerdict.Unusable)]
        public void EachPairOfOutcomesHasOneVerdict(int human, int? recommended, CaseAgentReplayVerdict expected)
        {
            ReplayVerdict.Of(human, recommended).Should().Be(expected);
        }

        [Fact]
        public void TheVerdictsOfARunAddUpToTheMetricsOfThatRun()
        {
            (int Human, int? Recommended)[] results = [(1, 1), (2, 2), (1, 2), (1, 0), (2, 1), (2, 0), (1, null)];

            var metrics = ReplayMetrics.Compute(results);
            var verdicts = results.Select(r => ReplayVerdict.Of(r.Human, r.Recommended)).ToList();

            verdicts.Count(v => v == CaseAgentReplayVerdict.Agreed).Should().Be(metrics.Agreed);
            verdicts.Count(v => v == CaseAgentReplayVerdict.MissedRisk).Should().Be(metrics.MissedRisk);
            verdicts.Count(v => v == CaseAgentReplayVerdict.OverEscalated).Should().Be(metrics.OverEscalation);
            verdicts.Count(v => v == CaseAgentReplayVerdict.Unusable).Should().Be(metrics.Unusable);
        }
    }
}
