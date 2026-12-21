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
                                          AND ("CaseId" IN (SELECT id FROM cases) OR "CaseKeyValue" = @value) RETURNING 1)
                                    SELECT (SELECT count(*) FROM ended) + (SELECT count(*) FROM ledger) + (SELECT count(*) FROM outbox)
                                           + (SELECT count(*) FROM emission) + (SELECT count(*) FROM decisions)
                                           + (SELECT count(*) FROM decision_log) AS "ProcessRowsScrubbed"
                                    """;

        public async Task<EraseSubjectProcessDataQueryDto> ExecuteAsync(int tenantRegistryId, string keyName,
            string keyValue, CancellationToken token = default)
        {
            var rows = await dbContext.QueryToListAsync<EraseSubjectProcessDataQueryDto>(
                Prefix + Body, token,
                ErasureSubjectSql.Parameters(tenantRegistryId, keyName, keyValue)).ConfigureAwait(false);

            return rows.First();
        }
    }
}