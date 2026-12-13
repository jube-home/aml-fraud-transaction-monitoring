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

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB.Data;

namespace Jube.Data.Query.ListAskJoobyConversationsQuery
{
    public class ListAskJoobyConversationsQuery(DbContext dbContext)
    {
        public const string Activity = """COALESCE(c."UpdatedDate", c."CreatedDate", TIMESTAMP 'epoch')""";

        public const string TextHits = """
                                       (
                                           SELECT t."Id"
                                           FROM "AskJoobyConversation" t
                                           WHERE to_tsvector('english', coalesce(t."Title", '')) @@ to_tsquery('english', @textQuery)
                                           UNION
                                           SELECT m."AskJoobyConversationId"
                                           FROM "AskJoobyMessage" m
                                           WHERE m."EntryTypeId" = 1
                                             AND to_tsvector('english', m."Content") @@ to_tsquery('english', @textQuery)
                                       )
                                       """;

        private const string Select = $"""
                                       SELECT c."Id", c."Guid", c."Title", c."CreatedUser", c."CreatedDate", c."UpdatedUser",
                                              c."UpdatedDate", {Activity} AS "ActivityDate"
                                       FROM "AskJoobyConversation" c
                                       WHERE c."TenantRegistryId" = @tenantRegistryId
                                         AND lower(c."CreatedUser") = @owner
                                         AND (c."Deleted" = 0 OR c."Deleted" IS NULL)
                                         AND (c."OriginId" IS NULL OR c."OriginId" = 1)
                                       """;

        private const string Before = $"""  AND ({Activity}, c."Id") < (@beforeDate, @beforeId)""";

        private const string Matching = $"""  AND c."Id" IN {TextHits}""";

        private const string Order = $"""ORDER BY {Activity} DESC, c."Id" DESC LIMIT @take""";

        public Task<List<ListAskJoobyConversationsQueryDto>> ExecuteAsync(int tenantRegistryId, string userName,
            string textQuery, DateTime? beforeDate, int? beforeId, int take, CancellationToken token = default)
        {
            var sql = Select;

            var parameters = new List<DataParameter>
            {
                new("tenantRegistryId", tenantRegistryId),
                new("owner", (userName ?? string.Empty).ToLowerInvariant()),
                new("take", take)
            };

            if (beforeDate is { } date && beforeId is { } id)
            {
                sql += "\n" + Before;
                parameters.Add(new DataParameter("beforeDate", DateTime.SpecifyKind(date, DateTimeKind.Unspecified)));
                parameters.Add(new DataParameter("beforeId", id));
            }

            if (string.IsNullOrEmpty(textQuery))
            {
                return dbContext.QueryToListAsync<ListAskJoobyConversationsQueryDto>(sql + "\n" + Order, token,
                    [.. parameters]);
            }

            sql += "\n" + Matching;
            parameters.Add(new DataParameter("textQuery", textQuery));

            return dbContext.QueryToListAsync<ListAskJoobyConversationsQueryDto>(sql + "\n" + Order, token,
                [.. parameters]);
        }
    }
}