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

using Jube.Dto.Repository.CaseAnalystAssessment;
using RulePoco = Jube.Data.Poco.CaseAnalystAssessment;

namespace Jube.Service.Repository.CaseAnalystAssessment
{
    internal static class CaseAnalystAssessmentMapper
    {
        public static CaseAnalystAssessmentDto ToDto(RulePoco rulePoco, string userName)
        {
            return new CaseAnalystAssessmentDto
            {
                Guid = rulePoco.Guid,
                CaseId = rulePoco.CaseId,
                LikelihoodId = rulePoco.LikelihoodId,
                Reason = rulePoco.Reason,
                ComputedLikelihoodProbability = rulePoco.ComputedLikelihoodProbability,
                CreatedUser = rulePoco.CreatedUser,
                CreatedDate = new DateTimeOffset(DateTime.SpecifyKind(rulePoco.CreatedDate, DateTimeKind.Utc)),
                WithdrawnDate = rulePoco.WithdrawnDate is { } withdrawn
                    ? new DateTimeOffset(DateTime.SpecifyKind(withdrawn, DateTimeKind.Utc))
                    : null,
                Mine = string.Equals(rulePoco.CreatedUser, userName, StringComparison.Ordinal)
            };
        }
    }
}
