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

using Jube.Dto.Repository.SanctionExemption;
using RulePoco = Jube.Data.Poco.SanctionExemption;

namespace Jube.Service.Repository.SanctionExemption
{
    internal static class SanctionExemptionMapper
    {
        public static SanctionExemptionDto ToDto(RulePoco rulePoco)
        {
            return new SanctionExemptionDto
            {
                Id = rulePoco.Id,
                ScreenedName = rulePoco.ScreenedName,
                SanctionEntrySourceId = rulePoco.SanctionEntrySourceId,
                SanctionEntryReference = rulePoco.SanctionEntryReference,
                Reason = rulePoco.Reason,
                ExpiryDate = rulePoco.ExpiryDate.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(rulePoco.ExpiryDate.Value, DateTimeKind.Utc))
                    : null,
                StateId = rulePoco.StateId,
                RequestedUser = rulePoco.RequestedUser,
                RequestedDate = new DateTimeOffset(DateTime.SpecifyKind(rulePoco.RequestedDate, DateTimeKind.Utc)),
                DecidedUser = rulePoco.DecidedUser,
                DecidedDate = rulePoco.DecidedDate.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(rulePoco.DecidedDate.Value, DateTimeKind.Utc))
                    : null,
                DecisionNote = rulePoco.DecisionNote,
                RetractedUser = rulePoco.RetractedUser,
                RetractedDate = rulePoco.RetractedDate.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(rulePoco.RetractedDate.Value, DateTimeKind.Utc))
                    : null
            };
        }

        public static List<SanctionExemptionDto> ToDto(IEnumerable<RulePoco> rulePocos)
        {
            return [.. rulePocos.Select(ToDto)];
        }
    }
}
