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
using LinqToDB.Data;

namespace Jube.Data.Query.GetAskJoobyBenchmarkSeedTenantQuery
{
    public class GetAskJoobyBenchmarkSeedTenantQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   SELECT p."TenantRegistryId"
                                   FROM "SeedProvenance" p
                                   WHERE p."SeedKey" = 'jube-seed:Seed:SeedSmokeTestConfiguration'
                                     AND p."TableName" = 'SeedUnit'
                                     AND p."Deleted" = 0
                                     AND p."TenantRegistryId" IS NOT NULL
                                   ORDER BY p."Id"
                                   LIMIT 1
                                   """;

        public async Task<GetAskJoobyBenchmarkSeedTenantQueryDto> ExecuteAsync(CancellationToken token = default)
        {
            var ids = await new CommandInfo(dbContext, Sql).QueryToListAsync<int>(token).ConfigureAwait(false);

            return new GetAskJoobyBenchmarkSeedTenantQueryDto
                { TenantRegistryId = ids.Count == 0 ? null : ids.First() };
        }
    }
}