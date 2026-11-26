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

using Jube.Data.Poco;
using Jube.Dto.Repository.Erasure;

namespace Jube.Service.Repository.Erasure
{
    internal static class ErasureMapper
    {
        public static ErasureRequestDto ToDto(ErasureRequest request)
        {
            return new ErasureRequestDto
            {
                Guid = request.Guid, KeyName = request.KeyName, KeyValue = request.KeyValue, Reason = request.Reason,
                StateId = request.StateId, RefusalReasonId = request.RefusalReasonId,
                ArchiveRowsFound = request.ArchiveRowsFound, ArchiveRowsRemoved = request.ArchiveRowsRemoved,
                GraphNodesRemoved = request.GraphNodesRemoved, GraphEdgesRemoved = request.GraphEdgesRemoved,
                CasePayloadsNulled = request.CasePayloadsNulled, RequestedUser = request.RequestedUser,
                RequestedDate = request.RequestedDate, DecidedUser = request.DecidedUser,
                DecidedDate = request.DecidedDate, DecisionNote = request.DecisionNote,
                ExecutedDate = request.ExecutedDate
            };
        }

        public static List<ErasureRequestDto> ToDto(IEnumerable<ErasureRequest> requests)
        {
            return [.. requests.Select(ToDto)];
        }
    }
}
