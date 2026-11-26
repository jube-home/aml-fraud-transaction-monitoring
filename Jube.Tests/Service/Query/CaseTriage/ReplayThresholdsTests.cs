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
using FluentAssertions;
using Jube.Service.Query.CaseTriage;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Service.Query.CaseTriage
{
    [Trait("Category", "Unit")]
    public sealed class ReplayThresholdsTests
    {
        [Fact]
        public void WithNothingSetTheDefaultsAreInForce()
        {
            ReplayThresholds.From(TestDynamicEnvironment.Create(new Dictionary<string, string>()))
                .Should().Be(ReplayThresholds.Default);

            ReplayThresholds.Default.Should().Be(new ReplayThresholds(30, 0.1, 0, 0.2, 0.25, 0.8));
        }

        [Fact]
        public void EachEnvironmentVariableSetsItsOwnThreshold()
        {
            var found = ReplayThresholds.From(TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["CaseTriageReplayMinimumScored"] = "50",
                ["CaseTriageReplayMaximumUnusableRate"] = "0.05",
                ["CaseTriageReplayMaximumMissedRiskRate"] = "0.02",
                ["CaseTriageReplayMaximumOverEscalationRate"] = "0.3",
                ["CaseTriageReplayMaximumInconclusiveRate"] = "0.4",
                ["CaseTriageReplayMinimumAgreementRate"] = "0.9"
            }));

            found.Should().Be(new ReplayThresholds(50, 0.05, 0.02, 0.3, 0.4, 0.9));
        }

        [Theory]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("-1")]
        [InlineData("1.5")]
        [InlineData("NaN")]
        public void AValueThatIsNotARateFallsBackToTheDefault(string value)
        {
            var found = ReplayThresholds.From(TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["CaseTriageReplayMinimumScored"] = value == "1.5" ? "x" : value,
                ["CaseTriageReplayMinimumAgreementRate"] = value
            }));

            (found.MinimumScored, found.MinimumAgreementRate).Should().Be((30, 0.8));
        }
    }
}
