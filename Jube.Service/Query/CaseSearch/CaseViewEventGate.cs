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

using Jube.Data.Context;
using Jube.Data.Repository;

namespace Jube.Service.Query.CaseSearch
{
    internal static class CaseViewEventGate
    {
        private static readonly TimeSpan repeatWindow = TimeSpan.FromSeconds(5);

        public static async Task<bool> ShouldRecordAsync(DbContext dbContext, string userName, int caseId,
            int caseEventTypeId, bool refresh, CancellationToken token = default)
        {
            var repository = new CaseEventRepository(dbContext, userName);

            if (refresh && await repository
                    .ExistsByCaseIdCaseEventTypeIdCreatedUserAsync(caseId, caseEventTypeId, token)
                    .ConfigureAwait(false))
            {
                return false;
            }

            var last = (await repository.GetByCaseIdOrderByIdDescAsync(caseId, 1, token).ConfigureAwait(false))
                .FirstOrDefault();

            return last is null
                   || last.CaseEventTypeId != caseEventTypeId
                   || last.CreatedUser != userName
                   || last.CreatedDate is null
                   || DateTime.UtcNow - DateTime.SpecifyKind(last.CreatedDate.Value, DateTimeKind.Utc) > repeatWindow;
        }
    }
}
