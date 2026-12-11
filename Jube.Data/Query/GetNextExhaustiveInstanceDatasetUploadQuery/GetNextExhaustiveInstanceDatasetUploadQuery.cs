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

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetNextExhaustiveInstanceDatasetUploadQuery
{
    public class GetNextExhaustiveInstanceDatasetUploadQuery(DbContext dbContext, string claimedBy)
    {
        private const string ClaimNextSql = """
                                            UPDATE "ExhaustiveInstanceDatasetUpload" AS r
                                            SET "StatusId" = 2,
                                                "StartDate" = @Now,
                                                "HeartbeatDate" = @Now,
                                                "ClaimedBy" = @ClaimedBy
                                            WHERE r."Id" = (
                                                SELECT p."Id"
                                                FROM "ExhaustiveInstanceDatasetUpload" AS p
                                                WHERE p."StatusId" = 1
                                                  AND COALESCE(p."Deleted", 0) = 0
                                                ORDER BY p."Id"
                                                LIMIT 1
                                                FOR UPDATE SKIP LOCKED)
                                              AND r."StatusId" = 1
                                              AND COALESCE(r."Deleted", 0) = 0
                                            RETURNING r."Id"
                                            """;

        public async Task<GetNextExhaustiveInstanceDatasetUploadQueryDto> ExecuteAsync(
            CancellationToken token = default)
        {
            var ids = await new CommandInfo(dbContext, ClaimNextSql,
                    new DataParameter("Now", DateTime.UtcNow, DataType.DateTime2),
                    new DataParameter("ClaimedBy", claimedBy, DataType.NVarChar))
                .QueryToListAsync<int>(token).ConfigureAwait(false);

            return ids.Count == 0 ? null : new GetNextExhaustiveInstanceDatasetUploadQueryDto { Id = ids.First() };
        }
    }
}
