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

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Extensions;
using Jube.Data.Query.Models;
using Jube.Data.Seeding;
using LinqToDB.Data;

namespace Jube.Data.Query.GetSeedAnchorsQuery
{
    public class GetSeedAnchorsQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT pg_temp.seed_tenant() AS "TenantRegistryId",
                                          pg_temp.seed_target() AS "TargetId",
                                          pg_temp.seed_model_id() AS "EntityAnalysisModelId",
                                          pg_temp.seed_model_guid() AS "EntityAnalysisModelGuid",
                                          pg_temp.seed_workflow_id() AS "CaseWorkflowId",
                                          pg_temp.seed_workflow_guid() AS "CaseWorkflowGuid",
                                          pg_temp.seed_workflow_name() AS "CaseWorkflowName",
                                          pg_temp.seed_role_guid() AS "AdministratorRoleGuid"
                                   """;

        public Task<SeedAnchorsRow> ExecuteAsync(CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(async () =>
            {
                await dbContext.ExecuteAsync(SeedAnchors.Sql, token).ConfigureAwait(false);

                return (await dbContext.QueryToArrayAsync<SeedAnchorsRow>(Sql, token).ConfigureAwait(false))
                    .Single();
            }, token);
        }
    }
}
