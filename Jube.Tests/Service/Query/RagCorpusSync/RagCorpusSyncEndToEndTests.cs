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
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository;
using Jube.Rag.Building;
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking.Models;
using Jube.Resources;
using Jube.Service.AskJoobyRagChunk;
using Jube.Service.Query.RagCorpusSync.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Rag.Building;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Query.RagCorpusSync
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RagCorpusSyncEndToEndTests(DatabaseFixture fx)
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static RagCorpusOptions Build(RagCorpusSandbox sandbox, bool check = false)
        {
            return new RagCorpusOptions
            {
                CorpusDirectory = sandbox.CorpusDirectory,
                Chunking = new ChunkingOptions { IncludeGenerated = true },
                Check = check
            };
        }

        private static Dictionary<string, byte[]> Files(string directory)
        {
            return Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
                .ToDictionary(f => Path.GetRelativePath(directory, f), File.ReadAllBytes);
        }

        private static RagCorpusLoadingNotice Notice(RagCorpusSyncScenario scenario)
        {
            return new RagCorpusLoadingNotice(
                async token => await new RagHashRepository(scenario.Context()).GetLatestRunningOrAppliedAsync(token),
                localizers.Create(typeof(AskJoobyRagCorpusResources)),
                new RagCorpusNoticeCache(TimeProvider.System, TimeSpan.Zero));
        }

        private static int WithoutVector(RagCorpusSandbox sandbox)
        {
            return sandbox.Rows().Values.Count(r => r.EmbeddingStateId != (byte)RagEmbeddingState.Embedded);
        }

        private static async Task<RagCorpusEmbedReport> EmbedAsync(RagCorpusSandbox sandbox,
            StubRagEmbeddingClient client)
        {
            using var embedder = new RagCorpusEmbedder(sandbox.CorpusDirectory, client, _ => { });

            return await embedder.RunAsync(CancellationToken.None);
        }

        [Fact]
        public async Task ABuiltCorpusIsLoadedThenEmbeddedAtBuildTimeReloadedAndConvergedAfterAChangeToOneSourceAsync()
        {
            await using var scenario = await RagCorpusSyncScenario.CreateAsync(fx);
            using var sandbox = new RagCorpusSandbox();
            var notice = Notice(scenario);

            (await notice.GetAsync()).Should()
                .Contain("Pasture", "nothing is applied, so the search carries the sentence");

            var built = await sandbox.BuildAsync(Build(sandbox));

            var first = await scenario.Job(null, directory: sandbox.CorpusDirectory).RunAsync();

            built.PendingCount.Should().BeGreaterThan(0);
            first.Outcome.Should().Be(RagCorpusSyncOutcome.Applied);
            first.Counters.PendingCount.Should().Be(built.PendingCount);
            (await scenario.ChunksAsync()).Values.Count(r => r is { Deleted: 0, Embedding: null })
                .Should().Be(WithoutVector(sandbox));
            (await notice.GetAsync()).Should().BeNull("an applied corpus carries no sentence");

            var engine = new StubRagEmbeddingClient();
            var embedded = await EmbedAsync(sandbox, engine);

            embedded.Embedded.Should().Be(built.PendingCount);
            embedded.Outstanding.Should().Be(0);

            var report = await sandbox.BuildAsync(Build(sandbox, true));

            report.PendingCount.Should().Be(0);
            report.StaleSourceCount.Should().Be(0);

            var second = await scenario.Job(null, directory: sandbox.CorpusDirectory).RunAsync();

            second.Outcome.Should().Be(RagCorpusSyncOutcome.Applied);
            second.Counters.PendingCount.Should().Be(0);
            second.Counters.InsertedCount.Should()
                .Be(built.PendingCount, "a row gains the vector the corpus now holds");
            second.Counters.RemovedCount.Should().Be(0);
            (await scenario.ChunksAsync()).Values.Count(r => r is { Deleted: 0, Embedding: null })
                .Should().Be(WithoutVector(sandbox));

            var restart = await scenario.Job(null, directory: sandbox.CorpusDirectory).RunAsync();

            restart.Outcome.Should().Be(RagCorpusSyncOutcome.InStep);
            (await scenario.RunsAsync()).Should().HaveCount(2);

            var before = Files(sandbox.CorpusDirectory);

            sandbox.Write(RagCorpusSandbox.WidgetCode,
                RagCorpusSandbox.Widget.Replace("return a + b;", "return a + b + 1;"));

            var rebuilt = await sandbox.BuildAsync(Build(sandbox));

            var after = Files(sandbox.CorpusDirectory);
            var changed = after.Keys.Union(before.Keys)
                .Where(k => !before.TryGetValue(k, out var b) || !after.TryGetValue(k, out var a) ||
                            !a.SequenceEqual(b))
                .ToList();

            changed.Should().Equal(
                [RagCorpusPaths.FileFor(RagCorpusSandbox.WidgetCode).Replace('/', Path.DirectorySeparatorChar)],
                "only the file of the changed source may change");

            var calls = engine.SentKeys.Count;
            var again = await EmbedAsync(sandbox, engine);

            rebuilt.PendingCount.Should().BeGreaterThan(0);
            again.Embedded.Should().Be(rebuilt.PendingCount);
            (engine.SentKeys.Count - calls).Should().Be(rebuilt.PendingCount, "only the changed chunks are sent");

            var converged = await scenario.Job(null, directory: sandbox.CorpusDirectory).RunAsync();

            converged.Outcome.Should().Be(RagCorpusSyncOutcome.Applied);
            converged.Counters.PendingCount.Should().Be(0);

            var rows = (await scenario.ChunksAsync()).Values.Where(r => r.Deleted == 0).ToList();

            rows.Should().HaveCount(sandbox.Rows().Count);
            rows.Count(r => r.Embedding == null).Should().Be(WithoutVector(sandbox));
            (await notice.GetAsync()).Should().BeNull();
        }
    }
}