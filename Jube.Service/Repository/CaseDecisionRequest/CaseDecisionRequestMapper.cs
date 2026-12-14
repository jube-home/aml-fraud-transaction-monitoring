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

using Jube.Dto.Repository.CaseDecisionRequest;
using Poco = Jube.Data.Poco.CaseDecisionRequest;

namespace Jube.Service.Repository.CaseDecisionRequest
{
    internal static class CaseDecisionRequestMapper
    {
        public static CaseDecisionRequestDto ToDto(Poco row)
        {
            return new CaseDecisionRequestDto
            {
                Id = row.Id,
                CaseId = row.CaseId,
                Kind = row.KindId,
                State = row.StateId,
                PayloadJson = row.PayloadJson,
                Requester = row.Requester,
                ProcessInstanceId = row.ProcessInstanceId,
                DecidedUser = row.DecidedUser,
                DecidedDate = row.DecidedDate,
                DecisionReason = row.DecisionReason,
                ErrorCode = row.ErrorCode,
                CreatedDate = row.CreatedDate,
                ExpiresDate = row.ExpiresDate
            };
        }

        public static List<CaseDecisionRequestReviewerDto> ToReviewerDtos(
            IEnumerable<Data.Poco.ProcessTaskCompletion> completions)
        {
            return
            [
                .. completions.Select(s => new CaseDecisionRequestReviewerDto
                {
                    User = s.CompletedUser,
                    Date = s.AcknowledgedDate ?? s.StartedDate
                })
            ];
        }
    }
}