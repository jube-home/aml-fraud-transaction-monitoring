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
using Jube.Data.Query.GetSubjectProcessScopeQuery.Models;

namespace Jube.Data.Query.GetSubjectProcessScopeQuery
{
    public class GetSubjectProcessScopeQuery(DbContext dbContext)
    {
        private const string Sql = $"""
                                    WITH subject AS ({ErasureSubjectSql.SubjectEntries}),
                                    cases AS ({ErasureSubjectSql.SubjectCases}),
                                    case_keys AS (SELECT id::text AS business_key FROM cases),
                                    engine_ids AS (
                                        SELECT "EngineInstanceId" AS id FROM "ProcessInstance"
                                        WHERE "TenantRegistryId" = @tenant AND "BusinessKey" IN (SELECT business_key FROM case_keys)
                                        UNION
                                        SELECT "ProcessInstanceId" FROM "ProcessStepLedger"
                                        WHERE "TenantRegistryId" = @tenant AND "BusinessKey" IN (SELECT business_key FROM case_keys))
                                    SELECT 'Engine' AS "Kind", id AS "Value" FROM engine_ids WHERE id IS NOT NULL
                                    """;

        public async Task<SubjectProcessScope> ExecuteAsync(int tenantRegistryId, string keyName, string keyValue,
            CancellationToken token = default)
        {
            var rows = await dbContext.QueryToListAsync<GetSubjectProcessScopeQueryDto>(Sql, token,
                ErasureSubjectSql.Parameters(tenantRegistryId, keyName, keyValue)).ConfigureAwait(false);

            return new SubjectProcessScope([.. rows.Where(w => w.Kind == "Engine").Select(s => s.Value)]);
        }
    }
}