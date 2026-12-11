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

using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB.Data;

namespace Jube.Data.Query.UpdateRagCorpusChunkMetadataBatchQuery
{
    public class UpdateRagCorpusChunkMetadataBatchQuery(DbContext dbContext)
    {
        public const string Statement = """
                                        WITH updated AS (
                                            UPDATE "AskJoobyRagChunk" c
                                            SET "ParentHash" = u."ParentHash",
                                                "SourceFile" = u."SourceFile",
                                                "StartLine" = u."StartLine",
                                                "EndLine" = u."EndLine",
                                                "RoutingDomainId" = u."RoutingDomainId",
                                                "SourceRoute" = u."SourceRoute",
                                                "SourceHash" = u."SourceHash",
                                                "RagHashId" = @ragHashId
                                            FROM unnest(@hashes::text[], @parentHashes::text[], @sourceFiles::text[],
                                                        @startLines::integer[], @endLines::integer[],
                                                        @routingDomainIds::smallint[], @sourceRoutes::text[],
                                                        @sourceHashes::text[])
                                                AS u("Hash", "ParentHash", "SourceFile", "StartLine", "EndLine",
                                                     "RoutingDomainId", "SourceRoute", "SourceHash")
                                            WHERE c."Hash" = u."Hash" AND c."Deleted" = 0
                                            RETURNING c."Id")
                                        SELECT count(*)::integer FROM updated
                                        """;

        public Task<int> ExecuteAsync(UpdateRagCorpusChunkMetadataBatch batch, int ragHashId,
            CancellationToken token = default)
        {
            return dbContext.ExecuteAsync<int>(Statement, token,
                new DataParameter("ragHashId", ragHashId),
                new DataParameter("hashes", batch.Hashes),
                new DataParameter("parentHashes", batch.ParentHashes),
                new DataParameter("sourceFiles", batch.SourceFiles),
                new DataParameter("startLines", batch.StartLines),
                new DataParameter("endLines", batch.EndLines),
                new DataParameter("routingDomainIds", batch.RoutingDomainIds),
                new DataParameter("sourceRoutes", batch.SourceRoutes),
                new DataParameter("sourceHashes", batch.SourceHashes));
        }
    }
}
