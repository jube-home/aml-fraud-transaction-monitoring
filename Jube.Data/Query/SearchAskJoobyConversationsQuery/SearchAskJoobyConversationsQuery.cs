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
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Query.ListAskJoobyConversationsQuery;
using LinqToDB.Data;
using Jube.Data.Query.SearchAskJoobyConversationsQuery.Models;

namespace Jube.Data.Query.SearchAskJoobyConversationsQuery
{
    public class SearchAskJoobyConversationsQuery(DbContext dbContext)
    {
        public const int ExcerptCharacters = 200;
        public const string MatchStart = "[[";
        public const string MatchStop = "]]";

        private const short UserFlagKind = 13;

        private const string Flagged = """
                                       EXISTS (
                                           SELECT 1
                                           FROM "AskJoobyTurnEvent" e
                                           JOIN "AskJoobyRun" fr ON fr."Id" = e."AskJoobyRunId"
                                           WHERE fr."AskJoobyConversationId" = c."Id" AND e."KindId" = @userFlagKind
                                       )
                                       """;

        private const string GuardRejected = """
                                             EXISTS (
                                                 SELECT 1 FROM "AskJoobyAgentGuardRejection" g
                                                 WHERE g."AskJoobyConversationId" = c."Id"
                                             )
                                             """;

        private const string FirstAsk = """
                                        (
                                            SELECT left(m."Content", @excerptCharacters)
                                            FROM "AskJoobyMessage" m
                                            WHERE m."AskJoobyConversationId" = c."Id" AND m."EntryTypeId" = 1 AND m."RoleId" = 1
                                            ORDER BY m."Id"
                                            LIMIT 1
                                        )
                                        """;

        private const string MatchedText = """
                                           COALESCE((
                                               SELECT ts_headline('english', left(m."Content", 4000), to_tsquery('english', @textQuery),
                                                          'MaxWords=24, MinWords=8, MaxFragments=1, StartSel=[[, StopSel=]]')
                                               FROM "AskJoobyMessage" m
                                               WHERE m."AskJoobyConversationId" = c."Id" AND m."EntryTypeId" = 1
                                                 AND to_tsvector('english', m."Content") @@ to_tsquery('english', @textQuery)
                                               ORDER BY m."Id"
                                               LIMIT 1
                                           ), ts_headline('english', coalesce(c."Title", ''), to_tsquery('english', @textQuery),
                                                  'StartSel=[[, StopSel=]]'))
                                           """;

        private static string Select(string excerpt)
        {
            return $"""
                    SELECT c."Id", c."Guid", c."TenantRegistryId", tr."Name" AS "TenantName", c."Title", c."CreatedUser",
                           c."OriginId", c."CreatedDate", COALESCE(c."UpdatedDate", c."CreatedDate") AS "ActivityDate",
                           (c."Deleted" = 1) AS "IsDeleted", c."DeletedDate", c."DeletedUser",
                           (SELECT COUNT(*) FROM "AskJoobyMessage" m
                            WHERE m."AskJoobyConversationId" = c."Id" AND m."EntryTypeId" = 1)::int AS "Messages",
                           (SELECT COUNT(*) FROM "AskJoobyRun" r
                            WHERE r."AskJoobyConversationId" = c."Id" AND r."ParentAskJoobyRunId" IS NULL)::int AS "Turns",
                           {Flagged} AS "Flagged",
                           {GuardRejected} AS "GuardRejected",
                           {excerpt} AS "Excerpt",
                           COALESCE((SELECT MAX(n."CaseId") FROM "CaseNote" n WHERE n."AskJoobyConversationId" = c."Id"),
                                    (SELECT MAX(a."CaseId") FROM "CaseAgentRun" a WHERE a."AskJoobyConversationId" = c."Id"))
                               AS "CaseId",
                           (SELECT MAX(r."ProcessInstanceId") FROM "AskJoobyRun" r
                            WHERE r."AskJoobyConversationId" = c."Id") AS "ProcessInstanceId"
                    FROM "AskJoobyConversation" c
                    LEFT JOIN "TenantRegistry" tr ON tr."Id" = c."TenantRegistryId"
                    WHERE TRUE
                    """;
        }

        public Task<List<SearchAskJoobyConversationsQueryDto>> ExecuteAsync(
            SearchAskJoobyConversationsQueryFilterDto filter, CancellationToken token = default)
        {
            var hasText = !string.IsNullOrEmpty(filter.TextQuery);
            var sql = new StringBuilder(Select(hasText ? MatchedText : FirstAsk));

            var parameters = new List<DataParameter>
            {
                new("userFlagKind", UserFlagKind),
                new("take", filter.Take)
            };

            if (hasText)
            {
                sql.Append("\n  AND c.\"Id\" IN ").Append(ListAskJoobyConversationsQuery.ListAskJoobyConversationsQuery.TextHits);
                parameters.Add(new DataParameter("textQuery", filter.TextQuery));
            }
            else
            {
                parameters.Add(new DataParameter("excerptCharacters", ExcerptCharacters));
            }

            if (filter.TenantRegistryId is { } tenant)
            {
                sql.Append("\n  AND c.\"TenantRegistryId\" = @tenantRegistryId");
                parameters.Add(new DataParameter("tenantRegistryId", tenant));
            }

            if (filter.ConversationId is { } conversation)
            {
                sql.Append("\n  AND c.\"Id\" = @conversationId");
                parameters.Add(new DataParameter("conversationId", conversation));
            }

            if (filter.AfterId is { } after)
            {
                sql.Append("\n  AND c.\"Id\" < @afterId");
                parameters.Add(new DataParameter("afterId", after));
            }

            if (filter.Automated)
            {
                sql.Append("\n  AND c.\"OriginId\" > 1");
            }
            else if (!string.IsNullOrWhiteSpace(filter.User))
            {
                sql.Append("\n  AND lower(c.\"CreatedUser\") = @user AND (c.\"OriginId\" IS NULL OR c.\"OriginId\" = 1)");
                parameters.Add(new DataParameter("user", filter.User.Trim().ToLowerInvariant()));
            }

            if (filter.OriginId is { } origin)
            {
                sql.Append(origin == 1
                    ? "\n  AND (c.\"OriginId\" IS NULL OR c.\"OriginId\" = 1)"
                    : "\n  AND c.\"OriginId\" = @originId");

                if (origin != 1)
                {
                    parameters.Add(new DataParameter("originId", (short)origin));
                }
            }

            if (filter.From is { } from)
            {
                sql.Append("\n  AND c.\"CreatedDate\" >= @from");
                parameters.Add(new DataParameter("from", DateTime.SpecifyKind(from, DateTimeKind.Unspecified)));
            }

            if (filter.To is { } to)
            {
                sql.Append("\n  AND c.\"CreatedDate\" < @to");
                parameters.Add(new DataParameter("to", DateTime.SpecifyKind(to, DateTimeKind.Unspecified)));
            }

            switch (filter.State)
            {
                case AskJoobyConversationSearchState.Active:
                    sql.Append("\n  AND (c.\"Deleted\" = 0 OR c.\"Deleted\" IS NULL)");

                    break;
                case AskJoobyConversationSearchState.Deleted:
                    sql.Append("\n  AND c.\"Deleted\" = 1");

                    break;
            }

            if (filter.Flagged)
            {
                sql.Append("\n  AND ").Append(Flagged);
            }

            if (filter.GuardRejected)
            {
                sql.Append("\n  AND ").Append(GuardRejected);
            }

            sql.Append("\nORDER BY c.\"Id\" DESC LIMIT @take");

            return dbContext.QueryToListAsync<SearchAskJoobyConversationsQueryDto>(sql.ToString(), token,
                [.. parameters]);
        }
    }
}