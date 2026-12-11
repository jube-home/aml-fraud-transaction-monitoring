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
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB.Data;

namespace Jube.Data.Query.RemoveRagCorpusChunkBatchQuery
{
    public class RemoveRagCorpusChunkBatchQuery(DbContext dbContext)
    {
        public const string DeletedUser = "RagCorpusSync";

        public const string Statement = """
                                        WITH removed AS (
                                            UPDATE "AskJoobyRagChunk"
                                            SET "Deleted" = 1,
                                                "DeletedDate" = @deletedDate,
                                                "DeletedUser" = @deletedUser,
                                                "Embedding" = NULL,
                                                "RagHashId" = @ragHashId
                                            WHERE "Hash" = ANY(@hashes) AND "Deleted" = 0
                                            RETURNING "Id")
                                        SELECT count(*)::integer FROM removed
                                        """;

        public Task<int> ExecuteAsync(IReadOnlyList<string> hashes, DateTime deletedDate, int ragHashId,
            CancellationToken token = default)
        {
            return dbContext.ExecuteAsync<int>(Statement, token,
                new DataParameter("deletedDate", deletedDate),
                new DataParameter("deletedUser", DeletedUser),
                new DataParameter("ragHashId", ragHashId),
                new DataParameter("hashes", hashes.ToArray()));
        }
    }
}
