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

using Jube.Dto.Options;
using Jube.Service.Repository.CaseSuppression.Models;

namespace Jube.Service.Repository.CaseSuppression
{
    public static class CaseSuppressionMakerStanding
    {
        public static CaseSuppressionMakerStandingResult Resolve(CaseSuppressionMakerFacts facts, bool anyForce,
            int requestTenantRegistryId)
        {
            if (!facts.IsUser || facts.WorkingTenantRegistryId is null)
            {
                return new CaseSuppressionMakerStandingResult(CaseSuppressionApplyBlock.MakerNotAUser, null);
            }

            if (!facts.IsActive)
            {
                return new CaseSuppressionMakerStandingResult(CaseSuppressionApplyBlock.MakerNotActive, null);
            }

            if (facts.WorkingTenantRegistryId != requestTenantRegistryId)
            {
                return new CaseSuppressionMakerStandingResult(CaseSuppressionApplyBlock.MakerInAnotherTenant, null);
            }

            if (!facts.HoldsOverridePermission)
            {
                return new CaseSuppressionMakerStandingResult(CaseSuppressionApplyBlock.MakerLacksPermission,
                    CaseSuppressionService.OverridePermission);
            }

            if (anyForce && !facts.HoldsForcePermission)
            {
                return new CaseSuppressionMakerStandingResult(CaseSuppressionApplyBlock.MakerLacksPermission,
                    CaseSuppressionService.ForcePermission);
            }

            return new CaseSuppressionMakerStandingResult(CaseSuppressionApplyBlock.None, null);
        }
    }
}
