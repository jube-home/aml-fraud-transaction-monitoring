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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository;
using Jube.Service.Query.Graph.Jobs;
using Jube.Service.Query.Graph.Jobs.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Migrations
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class GraphDemonstrationBuildSeedTests(DatabaseFixture fx)
    {
        private const string RegistryName = "Demonstration payments network";
        private const string AnchorAccount = "ACC-441";

        [Fact]
        public async Task TheDemonstrationAccountHasItsNeighbourhoodAfterTheFirstBuildCycleAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var registry =
                await dbContext.GraphRegistry.FirstOrDefaultAsync(r => r.Name == RegistryName && r.Deleted == 0);

            registry.Should().NotBeNull();
            var tenant = registry!.TenantRegistryId!.Value;
            var definitions = (await new GraphRegistryEdgeRepository(dbContext, tenant)
                    .GetByGraphRegistryGuidOrderByIdActiveOnlyAsync(registry.Guid))
                .Where(d => d is { KindId: 1 or 2 or 3, FromKey: not null, ToKey: not null })
                .Select(d => new GraphBuildDefinition(d.Guid, d.KindId!.Value, d.HalfLifeDays ?? 90, d.KindPrior ?? 1,
                    d.Restricted ?? 0))
                .ToList();
            var guids = definitions.Select(d => d.Guid).ToList();
            await dbContext.GraphBuildState.Where(b => guids.Contains(b.GraphRegistryEdgeGuid)).DeleteAsync();
            var job = new GraphBuildJob(fx.ConnectionString, TestLog.NoOp, 5000, 50, 365, 1000, false);

            await job.BuildTenantAsync(dbContext, tenant, definitions);

            var anchor = await dbContext.GraphNode.FirstOrDefaultAsync(n => n.TenantRegistryId == tenant
                                                                            && n.Key == "AccountId" &&
                                                                            n.Value == AnchorAccount);
            anchor.Should().NotBeNull();
            var neighbours = await NeighbourValuesAsync(dbContext, anchor!.Id);
            neighbours.Should().Contain(["ACC-02", "CASH-BRANCH-07"]);
            neighbours.Count.Should().BeGreaterThan(5);
        }

        private static async Task<List<string>> NeighbourValuesAsync(Data.Context.DbContext dbContext, long nodeId)
        {
            var ids = await dbContext.GraphEdge.Where(e => e.FromNodeId == nodeId).Select(e => e.ToNodeId)
                .Concat(dbContext.GraphEdge.Where(e => e.ToNodeId == nodeId).Select(e => e.FromNodeId))
                .Distinct().ToListAsync();

            return await dbContext.GraphNode.Where(n => ids.Contains(n.Id)).Select(n => n.Value).ToListAsync();
        }
    }
}