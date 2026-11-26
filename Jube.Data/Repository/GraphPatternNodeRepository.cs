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
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class GraphPatternNodeRepository(DbContext dbContext)
    {
        public Task<List<GraphPatternNode>> GetByGraphPatternIdsAsync(IReadOnlyCollection<long> graphPatternIds,
            CancellationToken token = default)
        {
            return dbContext.GraphPatternNode.Where(m => graphPatternIds.Contains(m.GraphPatternId)).ToListAsync(token);
        }

        public Task<List<GraphPatternNode>> GetByGraphPatternIdAsync(long graphPatternId, CancellationToken token = default)
        {
            return dbContext.GraphPatternNode.Where(m => m.GraphPatternId == graphPatternId).ToListAsync(token);
        }
    }
}
