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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Building;
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking.Models;
using Jube.Rag.Embedding.Interfaces;
using Jube.Rag.Embedding.Models;
using Jube.Rag.Reading;
using Xunit;

namespace Jube.Test.Rag.Building
{
    [Trait("Category", "Unit")]
    public sealed class RagCorpusEmbedderTests
    {
        private static async Task<RagCorpusSandbox> BuiltAsync()
        {
            var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync(new RagCorpusOptions
            {
                CorpusDirectory = sandbox.CorpusDirectory,
                Chunking = new ChunkingOptions { IncludeGenerated = true }
            });

            return sandbox;
        }

        private static async Task<RagCorpusEmbedReport> EmbedAsync(RagCorpusSandbox sandbox, IRagEmbeddingClient client,
            int slice = 512, List<string>? said = null)
        {
            using var embedder = new RagCorpusEmbedder(sandbox.CorpusDirectory, client, line => said?.Add(line), slice);

            return await embedder.RunAsync(CancellationToken.None);
        }

        private static List<string> Pending(RagCorpusSandbox sandbox)
        {
            return
            [
                .. sandbox.Rows().Values
                    .Where(r => r.EmbeddingStateId == (byte)RagEmbeddingState.Pending)
                    .Select(r => r.Hash)
            ];
        }

        private static void ShouldBeUnchanged(Dictionary<string, (byte[] Bytes, DateTime Written)> before,
            Dictionary<string, (byte[] Bytes, DateTime Written)> after)
        {
            after.Keys.Should().BeEquivalentTo(before.Keys);

            foreach (var (path, content) in before)
            {
                after[path].Bytes.Should().Equal(content.Bytes, path);
            }
        }

        [Fact]
        public async Task PendingChunksAreEmbeddedAndWrittenIntoTheirCorpusFilesAtHalfPrecisionAsync()
        {
            using var sandbox = await BuiltAsync();
            var pending = Pending(sandbox);
            var client = new StubRagEmbeddingClient();
            var said = new List<string>();

            var report = await EmbedAsync(sandbox, client, said: said);

            pending.Should().NotBeEmpty();
            client.SentKeys.Should().BeEquivalentTo(pending);
            report.Planned.Should().Be(pending.Count);
            report.Embedded.Should().Be(pending.Count);
            report.Outstanding.Should().Be(0);
            report.Requests.Should().Be(client.CallCount);
            report.StopReason.Should().BeNull();
            said.Should().Contain(l => l.Contains($"embedded {pending.Count} of {pending.Count}"));

            var rows = sandbox.Rows();

            foreach (var hash in pending)
            {
                rows[hash].EmbeddingStateId.Should().Be((byte)RagEmbeddingState.Embedded);
                RagHalfVector.Decode(rows[hash].Embedding!).Should()
                    .Equal(RagTestVectors.Halved(StubRagEmbeddingClient.VectorFor(hash)));
            }

            RagCorpusReader.Load(sandbox.CorpusDirectory).PendingCount.Should().Be(0);
        }

        [Fact]
        public async Task ASecondRunSendsNothingAndChangesNoFileAsync()
        {
            using var sandbox = await BuiltAsync();
            var client = new StubRagEmbeddingClient();

            await EmbedAsync(sandbox, client);

            var calls = client.CallCount;
            var before = sandbox.Files();

            var second = await EmbedAsync(sandbox, client);

            second.Planned.Should().Be(0);
            second.Embedded.Should().Be(0);
            second.Requests.Should().Be(0);
            second.StopReason.Should().BeNull();
            client.CallCount.Should().Be(calls);
            ShouldBeUnchanged(before, sandbox.Files());
        }

        [Theory]
        [InlineData(RagEmbeddingWarningCode.NotConfigured)]
        [InlineData(RagEmbeddingWarningCode.Unauthorized)]
        public async Task AFatalAnswerPartWayStopsKeepsWhatWasObtainedAndTheRerunSendsOnlyTheRestAsync(
            RagEmbeddingWarningCode code)
        {
            using var sandbox = await BuiltAsync();
            var pending = Pending(sandbox);
            var stopping = StubRagEmbeddingClient.FirstCallsThen(1, code);

            var stopped = await EmbedAsync(sandbox, stopping, 2);

            pending.Count.Should().BeGreaterThan(4);
            stopped.StopReason.Should().Be(code);
            stopping.CallCount.Should().Be(2, "the run stops at the first fatal answer");
            stopped.Embedded.Should().Be(2);
            stopped.Outstanding.Should().Be(pending.Count - 2);

            var obtained = stopping.Sent.First();
            var rows = sandbox.Rows();

            rows.Values.Where(r => pending.Contains(r.Hash) && r.EmbeddingStateId == (byte)RagEmbeddingState.Embedded)
                .Select(r => r.Hash).Should().BeEquivalentTo(obtained);

            var resuming = new StubRagEmbeddingClient();
            var resumed = await EmbedAsync(sandbox, resuming, 2);

            resuming.SentKeys.Should().BeEquivalentTo(pending.Except(obtained));
            resumed.Planned.Should().Be(pending.Count - 2);
            resumed.Embedded.Should().Be(pending.Count - 2);
            resumed.StopReason.Should().BeNull();
            RagCorpusReader.Load(sandbox.CorpusDirectory).PendingCount.Should().Be(0);
        }

        [Theory]
        [InlineData(RagEmbeddingWarningCode.RateLimited)]
        [InlineData(RagEmbeddingWarningCode.ServerError)]
        [InlineData(RagEmbeddingWarningCode.Unreachable)]
        [InlineData(RagEmbeddingWarningCode.Timeout)]
        public async Task ASliceThatObtainsNothingStopsTheRunWithItsTransientReasonAsync(RagEmbeddingWarningCode code)
        {
            using var sandbox = await BuiltAsync();
            var pending = Pending(sandbox);
            var client = StubRagEmbeddingClient.FirstCallsThen(1, code);

            var report = await EmbedAsync(sandbox, client, 2);

            pending.Count.Should().BeGreaterThan(4);
            report.StopReason.Should().Be(code);
            client.CallCount.Should().Be(2, "no further slice is sent once a slice obtains nothing");
            report.Embedded.Should().Be(2);
            report.Outstanding.Should().Be(pending.Count - 2);
        }

        [Fact]
        public async Task ASliceThatObtainsSomeVectorsGoesOnToTheNextSliceAsync()
        {
            using var sandbox = await BuiltAsync();
            var pending = Pending(sandbox);
            var answered = new HashSet<int>();
            var client = new StubRagEmbeddingClient((call, input) => answered.Add(call)
                ? StubRagEmbeddingClient.EmbeddedItem(input)
                : StubRagEmbeddingClient.PendingItem(input, RagEmbeddingWarningCode.RateLimited));

            var report = await EmbedAsync(sandbox, client, 2);

            client.CallCount.Should().Be((pending.Count + 1) / 2);
            report.StopReason.Should().BeNull();
            report.Embedded.Should().Be(client.CallCount);
            report.Outstanding.Should().Be(pending.Count - client.CallCount);
        }

        [Theory]
        [InlineData(7, false)]
        [InlineData(1024, true)]
        public async Task AnUnusableVectorIsNotWrittenAndTheChunkStaysPendingAsync(int width, bool notFinite)
        {
            using var sandbox = await BuiltAsync();
            var pending = Pending(sandbox);
            var before = sandbox.Files();
            var client = new StubRagEmbeddingClient((_, input) => new RagEmbeddingItem(input.Key,
                RagEmbeddingItemState.Embedded,
                [.. Enumerable.Repeat(notFinite ? float.NaN : 0.25f, width)], null));

            var report = await EmbedAsync(sandbox, client);

            report.Embedded.Should().Be(0);
            report.Outstanding.Should().Be(pending.Count);
            report.StopReason.Should().BeNull();
            ShouldBeUnchanged(before, sandbox.Files());
            Pending(sandbox).Should().BeEquivalentTo(pending);
        }

        [Fact]
        public async Task AChunkReportedThroughTheBatchCallbackAndAgainInTheFinalResultIsWrittenOnceAsync()
        {
            using var sandbox = await BuiltAsync();
            var pending = Pending(sandbox);
            var client = new StubRagEmbeddingClient(throughBatch: true);

            var report = await EmbedAsync(sandbox, client);

            report.Planned.Should().Be(pending.Count);
            report.Embedded.Should().Be(pending.Count,
                "a vector written from the callback is not counted or written again");
            report.Outstanding.Should().Be(0);
            Pending(sandbox).Should().BeEmpty();
        }
    }
}