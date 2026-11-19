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
using Jube.Data.Query.Models;
using LinqToDB.Data;

namespace Jube.Data.Query.EraseSubjectProcessDataQuery
{
    public class EraseSubjectProcessDataQuery(DbContext dbContext)
    {
        private const string Prefix = $"""
            WITH subject AS ({ErasureSubjectSql.SubjectEntries}),
            cases AS ({ErasureSubjectSql.SubjectCases}),
            case_keys AS (SELECT id::text AS business_key FROM cases),
            inst AS (SELECT "EngineInstanceId" AS id FROM "ProcessInstance"
                WHERE "TenantRegistryId" = @tenant AND "BusinessKey" IN (SELECT business_key FROM case_keys)
                  AND "EngineInstanceId" IS NOT NULL),
            """;

        private const string Body = """
            ended AS (UPDATE "ProcessInstance" SET "EndedNote" = NULL
                WHERE "TenantRegistryId" = @tenant AND "BusinessKey" IN (SELECT business_key FROM case_keys)
                  AND "EndedNote" IS NOT NULL RETURNING 1),
            ledger AS (UPDATE "ProcessStepLedger" SET "ResultJson" = NULL, "Message" = NULL
                WHERE "TenantRegistryId" = @tenant
                  AND ("BusinessKey" IN (SELECT business_key FROM case_keys) OR "ProcessInstanceId" IN (SELECT id FROM inst))
                  AND ("ResultJson" IS NOT NULL OR "Message" IS NOT NULL) RETURNING 1),
            outbox AS (UPDATE "ProcessOutbox" SET "VariablesJson" = NULL,
                    "StatusId" = CASE WHEN "StatusId" IN (1, 2) THEN 4 ELSE "StatusId" END,
                    "ReasonCode" = CASE WHEN "StatusId" IN (1, 2) THEN 'Erased' ELSE "ReasonCode" END
                WHERE "TenantRegistryId" = @tenant
                  AND ("BusinessKey" IN (SELECT business_key FROM case_keys) OR "OriginProcessInstanceId" IN (SELECT id FROM inst))
                  AND ("VariablesJson" IS NOT NULL OR "StatusId" IN (1, 2)) RETURNING 1),
            emission AS (UPDATE "ProcessEmission" SET "EventJson" = '{}'::jsonb
                WHERE "TenantRegistryId" = @tenant AND "BusinessKey" IN (SELECT business_key FROM case_keys)
                  AND "EventJson" <> '{}'::jsonb RETURNING 1),
            decisions AS (UPDATE "CaseDecisionRequest" SET "PayloadJson" = '{}'::jsonb, "FingerprintJson" = NULL, "DecisionReason" = NULL
                WHERE "TenantRegistryId" = @tenant AND "CaseId" IN (SELECT id FROM cases) RETURNING 1),
            decision_log AS (DELETE FROM "ProcessDecisionLog"
                WHERE "TenantRegistryId" = @tenant
                  AND ("CaseId" IN (SELECT id FROM cases) OR "CaseKeyValue" = @value) RETURNING 1),
            convs AS (SELECT "Id" AS id FROM "AskJoobyConversation" WHERE "TenantRegistryId" = @tenant AND "Id" = ANY(
            """;

        private const string Tail = """
            )),
            runs AS (SELECT "Id" AS id FROM "AskJoobyRun" WHERE "AskJoobyConversationId" IN (SELECT id FROM convs)),
            messages AS (UPDATE "AskJoobyMessage" SET "Content" = NULL, "Detail" = NULL
                WHERE "AskJoobyConversationId" IN (SELECT id FROM convs) AND ("Content" IS NOT NULL OR "Detail" IS NOT NULL) RETURNING 1),
            calls AS (UPDATE "AskJoobyToolCall" SET "Arguments" = NULL, "Result" = NULL
                WHERE "AskJoobyRunId" IN (SELECT id FROM runs) AND ("Arguments" IS NOT NULL OR "Result" IS NOT NULL) RETURNING 1),
            run_rows AS (UPDATE "AskJoobyRun" SET "Task" = NULL, "Result" = NULL
                WHERE "Id" IN (SELECT id FROM runs) AND ("Task" IS NOT NULL OR "Result" IS NOT NULL) RETURNING 1),
            titles AS (UPDATE "AskJoobyConversation" SET "Title" = NULL
                WHERE "Id" IN (SELECT id FROM convs) AND "Title" IS NOT NULL RETURNING 1),
            memories AS (DELETE FROM "AskJoobyMemory" WHERE "AskJoobyConversationId" IN (SELECT id FROM convs) RETURNING 1),
            caches AS (DELETE FROM "AskJoobyDataCache" WHERE "AskJoobyConversationId" IN (SELECT id FROM convs) RETURNING 1)
            SELECT (SELECT count(*) FROM ended) + (SELECT count(*) FROM ledger) + (SELECT count(*) FROM outbox)
                   + (SELECT count(*) FROM emission) + (SELECT count(*) FROM decisions)
                   + (SELECT count(*) FROM decision_log) AS "ProcessRowsScrubbed",
                   (SELECT count(*) FROM messages) + (SELECT count(*) FROM calls) + (SELECT count(*) FROM run_rows)
                   + (SELECT count(*) FROM titles) + (SELECT count(*) FROM memories) + (SELECT count(*) FROM caches)
                   AS "ConversationRowsScrubbed"
            """;

        public async Task<EraseSubjectProcessDataQueryDto> ExecuteAsync(int tenantRegistryId, string keyName,
            string keyValue, IReadOnlyCollection<int> conversationIds, CancellationToken token = default)
        {
            var array = conversationIds.Count == 0
                ? "ARRAY[]::int[]"
                : "ARRAY[" + string.Join(",", conversationIds.Select(s => s.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]::int[]";

            var rows = await dbContext.QueryToListAsync<EraseSubjectProcessDataQueryDto>(
                Prefix + Body + array + Tail, token,
                ErasureSubjectSql.Parameters(tenantRegistryId, keyName, keyValue)).ConfigureAwait(false);

            return rows.First();
        }
    }
}
