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

using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query.GetAskJoobyRagChunkByHashQuery;
using Jube.Data.Query.GetAskJoobyRagChunkByParentHashQuery;
using Jube.Data.Query.GetAskJoobyRagChunkByQualifiedNameQuery;
using Jube.Data.Query.GetAskJoobyStartupStatsQuery;
using Jube.Data.Query.SearchAskJoobyRagChunkQuery;
using Jube.Data.Reporting;
using Jube.Rag.Reading;
using Jube.Service.DynamicSql;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Service.Query.RagCorpusSync
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RagChunkReadersLogicalDeleteTests(DatabaseFixture fx)
    {
        private const string LiveHash = "11111111111111111111111111111111";
        private const string DeadHash = "22222222222222222222222222222222";
        private const string Parent = "33333333333333333333333333333333";

        private static async Task SeedPairAsync(RagCorpusSyncScenario scenario)
        {
            await scenario.SeedAsync(LiveHash, "Cows graze the pasture and chew the cud slowly.", Parent,
                "docs/Live.md", 1, 4, SyntheticRagChunk.VectorFor(1), 0, "Live.Chunk");

            await scenario.SeedAsync(DeadHash, "Cows graze the pasture and chew the cud slowly, as the deleted twin.",
                Parent, "docs/Dead.md", 1, 4, SyntheticRagChunk.VectorFor(2), 1, "Dead.Chunk");
        }

        [Fact]
        public async Task TheByHashLookupDoesNotReturnALogicallyDeletedChunkAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await SeedPairAsync(scenario);
            await using var dbContext = scenario.Context();

            var rows = await new GetAskJoobyRagChunkByHashQuery(dbContext).ExecuteAsync([LiveHash, DeadHash]);

            rows.Select(r => r.Hash).Should().Equal(LiveHash);
        }

        [Fact]
        public async Task TheByParentLookupDoesNotReturnALogicallyDeletedChunkAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await SeedPairAsync(scenario);
            await using var dbContext = scenario.Context();

            var rows = await new GetAskJoobyRagChunkByParentHashQuery(dbContext).ExecuteAsync([Parent], [3]);

            rows.Select(r => r.Hash).Should().Equal(LiveHash);
        }

        [Fact]
        public async Task TheByQualifiedNameLookupDoesNotReturnALogicallyDeletedChunkAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await SeedPairAsync(scenario);
            await using var dbContext = scenario.Context();

            var rows = await new GetAskJoobyRagChunkByQualifiedNameQuery(dbContext)
                .ExecuteAsync(["Live.Chunk", "Dead.Chunk"]);

            rows.Select(r => r.Hash).Should().Equal(LiveHash);
        }

        [Fact]
        public async Task TheTextOnlySearchDoesNotReturnALogicallyDeletedChunkAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await SeedPairAsync(scenario);
            await using var dbContext = scenario.Context();

            var rows = await new SearchAskJoobyRagChunkQuery(dbContext).ExecuteAsync("pasture cud", null, 10);

            rows.Select(r => r.Hash).Should().Equal(LiveHash);
        }

        [Fact]
        public async Task TheHybridSearchDoesNotReturnALogicallyDeletedChunkEvenWhenItsVectorIsTheNearestAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await SeedPairAsync(scenario);
            await using var dbContext = scenario.Context();

            var nearestIsTheDeletedOne = RagCorpusReader.VectorText(SyntheticRagChunk.VectorFor(2));

            var rows = await new SearchAskJoobyRagChunkQuery(dbContext)
                .ExecuteAsync("pasture cud", nearestIsTheDeletedOne, 10);

            rows.Select(r => r.Hash).Should().Equal(LiveHash);
        }

        [Fact]
        public async Task TheStartupCountDoesNotCountALogicallyDeletedChunkAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await SeedPairAsync(scenario);
            await using var dbContext = scenario.Context();

            var stats = await new GetAskJoobyStartupStatsQuery(dbContext).ExecuteAsync(-1, "nobody");

            stats.Bites.Should().Be(1);
        }

        [Fact]
        public async Task TheDynamicSqlTemplateForTheTableLeavesOutALogicallyDeletedChunkAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            await SeedPairAsync(scenario);
            await using var dbContext = scenario.Context();

            var allowed = DynamicSqlTableAccess.BuildAllowedTables("someone", _ => true);

            allowed["AskJoobyRagChunk"].Should().Contain("\"Deleted\" = 0");

            var hashes = await dbContext.QueryToArrayAsync<string>(
                "SELECT x.\"Hash\" FROM (" + allowed["AskJoobyRagChunk"] + ") x");

            hashes.Should().Equal(LiveHash);
        }

        [Fact]
        public void DynamicSqlMayNotReadTheSyncHistoryTable()
        {
            var allowed = DynamicSqlTableAccess.BuildAllowedTables("someone", _ => true);

            allowed.Should().NotContainKey("RagHash");

            var rewrite = () => PostgresSqlValidator.RewriteTableReferences("SELECT * FROM \"RagHash\"", allowed);
            var direct = () => PostgresSqlValidator.AssertSelectOnly("SELECT * FROM \"RagHash\"", true);

            rewrite.Should().Throw<InvalidOperationException>();
            direct.Should().Throw<InvalidOperationException>();
        }
    }
}
