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
using Jube.Dto.Options;

namespace Jube.CaseRisk
{
    public static class EntityRiskSuggester
    {
        public const int Low = 1;
        public const int Medium = 2;
        public const int High = 3;
        public const int NearDistance = 2;

        public static EntityRiskSuggestion Suggest(EntityRiskEvidence evidence)
        {
            var factors = new List<EntityRiskFactor>();
            int? tier = null;

            if (evidence.ConfirmedWithinYear > 0)
            {
                Raise(EntityRiskFactor.ConfirmedCaseWithinYear, High);
            }
            else if (evidence.ConfirmedCases > 0)
            {
                Raise(EntityRiskFactor.OlderConfirmedCase, Medium);
            }

            if (evidence.SanctionMatchesNotExempted > 0)
            {
                Raise(EntityRiskFactor.SanctionMatchNotExempted, High);
            }

            if (evidence.DistanceToConfirmed is >= 1 and <= NearDistance)
            {
                Raise(EntityRiskFactor.NearConfirmedCase, Medium);
            }

            if (evidence is { ClosedCases: > 0, ConfirmedCases: 0 })
            {
                Raise(EntityRiskFactor.ClosedCasesNoneConfirmed, Low);
            }

            return new EntityRiskSuggestion(tier, factors);

            void Raise(EntityRiskFactor factor, int to)
            {
                factors.Add(factor);
                tier = Math.Max(tier ?? 0, to);
            }
        }
    }
}