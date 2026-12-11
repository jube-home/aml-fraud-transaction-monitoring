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
using LinqToDB.Async;

namespace Jube.Data.Query.GetGraphRegistryNodesQuery
{
    public class GetGraphRegistryNodesQuery(DbContext dbContext)
    {
        private const byte CaseEdgeKindId = 5;

        public async Task<List<GetGraphRegistryNodesQueryDto>> ExecuteAsync(int tenantRegistryId, int graphRegistryId,
            CancellationToken token = default)
        {
            var edges = await dbContext.GraphRegistryEdge
                .Where(e => e.GraphRegistry.TenantRegistryId == tenantRegistryId
                            && e.GraphRegistryId == graphRegistryId
                            && (e.GraphRegistry.Deleted == null || e.GraphRegistry.Deleted == 0)
                            && e.KindId != CaseEdgeKindId
                            && (e.Deleted == null || e.Deleted == 0))
                .Select(e => new
                    { e.FromKey, e.ToKey, e.FromNodeKey, e.ToNodeKey, e.EntityAnalysisModelGuid })
                .ToListAsync(token).ConfigureAwait(false);

            var models = await dbContext.EntityAnalysisModel
                .Where(m => m.TenantRegistryId == tenantRegistryId && (m.Deleted == null || m.Deleted == 0))
                .Select(m => new { m.Guid, m.Name })
                .ToListAsync(token).ConfigureAwait(false);

            return
            [
                .. edges.SelectMany(e => new[]
                    {
                        new GetGraphRegistryNodesQueryDto
                        {
                            Node = e.FromNodeKey ?? e.FromKey,
                            Field = e.FromKey,
                            ModelName = models.FirstOrDefault(m => m.Guid == e.EntityAnalysisModelGuid)?.Name
                        },
                        new GetGraphRegistryNodesQueryDto
                        {
                            Node = e.ToNodeKey ?? e.ToKey,
                            Field = e.ToKey,
                            ModelName = models.FirstOrDefault(m => m.Guid == e.EntityAnalysisModelGuid)?.Name
                        }
                    })
                    .Where(n => !string.IsNullOrWhiteSpace(n.Node))
            ];
        }
    }
}
