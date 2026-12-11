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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB.Data;

namespace Jube.Data.Query.UpsertRagCorpusChunkBatchQuery
{
    public class UpsertRagCorpusChunkBatchQuery(DbContext dbContext)
    {
        public const string Statement = """
                                        WITH upserted AS (
                                            INSERT INTO "AskJoobyRagChunk"
                                                ("Hash", "ParentHash", "CategoryId", "KindId", "SourceFile", "StartLine",
                                                 "EndLine", "QualifiedName", "Content", "Embedding", "RoutingDomainId",
                                                 "SourceRoute", "SourceHash", "RagHashId", "CreatedDate", "Deleted",
                                                 "DeletedDate", "DeletedUser")
                                            SELECT u."Hash", u."ParentHash", u."CategoryId", u."KindId", u."SourceFile",
                                                   u."StartLine", u."EndLine", u."QualifiedName", u."Content",
                                                   NULLIF(u."Embedding", '')::halfvec, u."RoutingDomainId", u."SourceRoute",
                                                   u."SourceHash", @ragHashId, @createdDate, 0, NULL, NULL
                                            FROM unnest(@hashes::text[], @parentHashes::text[], @categoryIds::smallint[],
                                                        @kindIds::smallint[], @sourceFiles::text[], @startLines::integer[],
                                                        @endLines::integer[], @qualifiedNames::text[], @contents::text[],
                                                        @embeddings::text[], @routingDomainIds::smallint[],
                                                        @sourceRoutes::text[], @sourceHashes::text[])
                                                AS u("Hash", "ParentHash", "CategoryId", "KindId", "SourceFile",
                                                     "StartLine", "EndLine", "QualifiedName", "Content", "Embedding",
                                                     "RoutingDomainId", "SourceRoute", "SourceHash")
                                            ON CONFLICT ("Hash") DO UPDATE SET
                                                "ParentHash" = EXCLUDED."ParentHash",
                                                "CategoryId" = EXCLUDED."CategoryId",
                                                "KindId" = EXCLUDED."KindId",
                                                "SourceFile" = EXCLUDED."SourceFile",
                                                "StartLine" = EXCLUDED."StartLine",
                                                "EndLine" = EXCLUDED."EndLine",
                                                "QualifiedName" = EXCLUDED."QualifiedName",
                                                "Content" = EXCLUDED."Content",
                                                "Embedding" = COALESCE(EXCLUDED."Embedding", "AskJoobyRagChunk"."Embedding"),
                                                "RoutingDomainId" = EXCLUDED."RoutingDomainId",
                                                "SourceRoute" = EXCLUDED."SourceRoute",
                                                "SourceHash" = EXCLUDED."SourceHash",
                                                "RagHashId" = EXCLUDED."RagHashId",
                                                "Deleted" = 0,
                                                "DeletedDate" = NULL,
                                                "DeletedUser" = NULL
                                            RETURNING "Id")
                                        SELECT count(*)::integer FROM upserted
                                        """;

        public Task<int> ExecuteAsync(UpsertRagCorpusChunkBatch batch, int ragHashId, DateTime createdDate,
            CancellationToken token = default)
        {
            return dbContext.ExecuteAsync<int>(Statement, token,
                new DataParameter("createdDate", createdDate),
                new DataParameter("ragHashId", ragHashId),
                new DataParameter("hashes", batch.Hashes),
                new DataParameter("parentHashes", batch.ParentHashes),
                new DataParameter("categoryIds", batch.CategoryIds),
                new DataParameter("kindIds", batch.KindIds),
                new DataParameter("sourceFiles", batch.SourceFiles),
                new DataParameter("startLines", batch.StartLines),
                new DataParameter("endLines", batch.EndLines),
                new DataParameter("qualifiedNames", batch.QualifiedNames),
                new DataParameter("contents", batch.Contents),
                new DataParameter("embeddings", batch.Embeddings),
                new DataParameter("routingDomainIds", batch.RoutingDomainIds),
                new DataParameter("sourceRoutes", batch.SourceRoutes),
                new DataParameter("sourceHashes", batch.SourceHashes));
        }
    }
}
