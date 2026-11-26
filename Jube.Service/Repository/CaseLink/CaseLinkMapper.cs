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

using Jube.Dto.Repository.CaseLink;
using CasePoco = Jube.Data.Poco.Case;
using RulePoco = Jube.Data.Poco.CaseLink;

namespace Jube.Service.Repository.CaseLink
{
    internal static class CaseLinkMapper
    {
        public static List<CaseLinkDto> ToDto(IEnumerable<RulePoco> links, IEnumerable<CasePoco> cases, int caseId)
        {
            return
            [
                .. from link in links
                let otherId = link.CaseIdLow == caseId ? link.CaseIdHigh : link.CaseIdLow
                join other in cases on otherId equals other.Id
                select new CaseLinkDto
                {
                    OtherCaseId = otherId,
                    CaseKey = other.CaseKey,
                    CaseKeyValue = other.CaseKeyValue,
                    ClosedStatusId = other.ClosedStatusId.GetValueOrDefault(),
                    Reason = link.Reason,
                    CreatedUser = link.CreatedUser,
                    CreatedDate = new DateTimeOffset(DateTime.SpecifyKind(link.CreatedDate, DateTimeKind.Utc))
                }
            ];
        }
    }
}
