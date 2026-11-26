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

using Jube.CaseRisk.Models;

namespace Jube.CaseRisk
{
    public static class CaseRiskCalculator
    {
        public static CaseRiskResult Assess(CaseRiskInputs inputs, CaseRiskSettings settings)
        {
            var baseRate = LikelihoodCalculator.EstimateBaseRate(inputs.ConfirmedInWorkflow, inputs.ClosedInWorkflow,
                settings);

            var likelihood = LikelihoodCalculator.Compute(baseRate, inputs.ClosedInWorkflow, inputs.Evidence,
                settings);
            var impact = ImpactCalculator.Compute(inputs.Impact, settings);
            var lane = LaneCalculator.Decide(inputs.Lane, settings);
            var harm = PriorityCalculator.ExpectedHarm(likelihood.Probability, impact.Band, settings);

            return new CaseRiskResult(likelihood, impact, lane, harm, PriorityCalculator.Priority(harm, settings));
        }
    }
}
