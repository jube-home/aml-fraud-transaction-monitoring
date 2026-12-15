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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Building.Models;
using Jube.Service.Query.RagCorpusSync.Models;
using Jube.Test.Infrastructure.ApplicationRole;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.Service.Query.RagCorpusSync
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RagCorpusSyncRestrictedRoleTests(DatabaseFixture fx)
    {
        [FactIfRestrictedApplicationRole]
        public async Task TheWholeSyncIncludingRemovalRunsAsTheRestrictedApplicationRoleWithNoDeleteGrantAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var corpus = SyntheticRagCorpus.Standard(2, 6);

            await scenario.SeedFromCorpusAsync(corpus, c => c.State != RagEmbeddingState.Pending);
            await scenario.SeedAsync("fedcba9876543210fedcba9876543210", "legacy only", null, "docs/Gone.md", 1, 2,
                SyntheticRagChunk.VectorFor(3));

            corpus.Write();

            var result = await scenario.Job(corpus, restricted: true).RunAsync();

            fx.RunsAsRestrictedApplicationRole.Should().BeTrue();
            result.Outcome.Should().Be(RagCorpusSyncOutcome.Applied);
            result.Counters.RemovedCount.Should().Be(1);
            RagCorpusSyncAssertions.LiveRowsEqualTheCorpus(await scenario.ChunksAsync(), corpus);

            var act = async () =>
            {
                // ReSharper disable once AccessToDisposedClosure
                await using var connection = new NpgsqlConnection(scenario.ApplicationConnectionString);
                await TransientStep.OpenAsync(connection);
                await using var command =
                    new NpgsqlCommand("DELETE FROM \"AskJoobyRagChunk\" WHERE \"Id\" = -1", connection);
                await command.ExecuteNonQueryAsync();
            };

            (await act.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("42501");
        }
    }
}