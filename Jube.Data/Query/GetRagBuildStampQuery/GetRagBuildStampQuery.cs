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

namespace Jube.Data.Query.GetRagBuildStampQuery
{
    public class GetRagBuildStampQuery(DbContext dbContext)
    {
        private const string Sql =
            "SELECT left(\"Sha256\", 12) FROM \"RagHash\" WHERE \"Deleted\" = 0 AND \"StatusId\" = 2 ORDER BY \"Id\" DESC LIMIT 1";

        public async Task<GetRagBuildStampQueryDto> ExecuteAsync(CancellationToken token = default)
        {
            var value = await new CommandInfo(dbContext, Sql).QueryToListAsync<string>(token).ConfigureAwait(false);

            return new GetRagBuildStampQueryDto { Stamp = "rag-" + (value.Count > 0 ? value[0] : "none") };
        }
    }
}
