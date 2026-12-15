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
using Jube.CaseRisk;
using Jube.CaseRisk.Models;
using Jube.Dto.Options;
using Xunit;

namespace Jube.Test.CaseRisk
{
    [Trait("Category", "Unit")]
    public class OutcomeCoverageTests
    {
        [Theory]
        [InlineData(new int[0], CaseRiskLearningGap.NoOutcome)]
        [InlineData(new[] { 0, 0 }, CaseRiskLearningGap.NoOutcome)]
        [InlineData(new[] { 1, 0 }, CaseRiskLearningGap.NoNotConfirmed)]
        [InlineData(new[] { 2 }, CaseRiskLearningGap.NoConfirmed)]
        [InlineData(new[] { 0, 1, 2 }, CaseRiskLearningGap.None)]
        public void ReportsWhatTheStatusesAreMissing(int[] outcomes, CaseRiskLearningGap expected)
        {
            OutcomeCoverage.Gap(outcomes).Should().Be(expected);
        }

        [Fact]
        public void AnEmptySettingIsShownWithTheEnvironmentValue()
        {
            var settings = CaseRiskSettingsResolver.Effective(new CaseRiskSettings { Kappa = 0.55 },
                new CaseRiskOverrides { PriorStrength = 40, MoneyBands = "1,2,3,4" });

            settings.Should().HaveCount(9);
            settings.Single(s => s.Kind == CaseRiskSettingKind.Kappa).Should()
                .Be(new EffectiveCaseRiskSetting(CaseRiskSettingKind.Kappa, "0.55", true));
            settings.Single(s => s.Kind == CaseRiskSettingKind.PriorStrength).Should()
                .Be(new EffectiveCaseRiskSetting(CaseRiskSettingKind.PriorStrength, "40", false));
            settings.Single(s => s.Kind == CaseRiskSettingKind.MoneyBands).Should()
                .Be(new EffectiveCaseRiskSetting(CaseRiskSettingKind.MoneyBands, "1,2,3,4", false));
        }
    }
}