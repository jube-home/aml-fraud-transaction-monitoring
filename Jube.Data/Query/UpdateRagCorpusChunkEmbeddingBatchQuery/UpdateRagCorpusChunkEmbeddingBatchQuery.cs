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

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB.Data;

namespace Jube.Data.Query.UpdateRagCorpusChunkEmbeddingBatchQuery
{
    public class UpdateRagCorpusChunkEmbeddingBatchQuery(DbContext dbContext)
    {
        public const string Statement = """
                                        WITH updated AS (
                                            UPDATE "AskJoobyRagChunk" c
                                            SET "Embedding" = u."Embedding"::halfvec,
                                                "RagHashId" = @ragHashId
                                            FROM unnest(@hashes::text[], @embeddings::text[]) AS u("Hash", "Embedding")
                                            WHERE c."Hash" = u."Hash" AND c."Deleted" = 0 AND c."Embedding" IS NULL
                                            RETURNING c."Id")
                                        SELECT count(*)::integer FROM updated
                                        """;

        public Task<int> ExecuteAsync(IReadOnlyList<string> hashes, IReadOnlyList<string> embeddings, int ragHashId,
            CancellationToken token = default)
        {
            return dbContext.ExecuteAsync<int>(Statement, token,
                new DataParameter("ragHashId", ragHashId),
                new DataParameter("hashes", hashes.ToArray()),
                new DataParameter("embeddings", embeddings.ToArray()));
        }
    }
}
