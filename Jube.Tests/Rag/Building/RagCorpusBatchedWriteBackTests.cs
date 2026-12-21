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
using Jube.Rag.Building;
using Jube.Test.Rag.Embedding;
using Xunit;

namespace Jube.Test.Rag.Building
{
    [Trait("Category", "Unit")]
    public sealed class RagCorpusBatchedWriteBackTests
    {
        private static void Apply(RagCorpusSandbox sandbox, IEnumerable<Jube.Rag.Chunking.Models.RenderedChunk> chunks)
        {
            foreach (var group in chunks.GroupBy(c => c.RelativePath))
            {
                RagCorpusWriteBack.Apply(sandbox.CorpusDirectory, group.Key,
                    group.ToDictionary(c => c.Hash,
                        IReadOnlyList<float> (c) => FakeEmbeddingEngine.VectorFor(c.Markdown)));
            }
        }

        [Fact]
        public async Task
            ASourceWrittenBackInSeveralBatchesAndAgainIsByteIdenticalToASingleWriteBackOfTheSameVectorsAsync()
        {
            using var batched = new RagCorpusSandbox();
            using var single = new RagCorpusSandbox();

            await batched.BuildAsync();

            var targets = batched.Chunked().Where(c => c.IsMatchTarget)
                .OrderBy(c => c.Hash, System.StringComparer.Ordinal).ToList();
            var first = targets.Where((_, i) => i % 2 == 0).ToList();
            var second = targets.Where((_, i) => i % 2 == 1).ToList();

            Apply(batched, first);
            Apply(batched, second);
            Apply(batched, first);
            Apply(batched, second);

            await single.BuildAsync();
            single.WriteBackAll();

            var left = batched.Files();
            var right = single.Files();

            first.Should().NotBeEmpty();
            second.Should().NotBeEmpty();
            left.Keys.Order().Should().Equal(right.Keys.Order());

            foreach (var (path, content) in left)
            {
                content.Bytes.Should().Equal(right[path].Bytes, path);
            }
        }

        [Fact]
        public async Task WritingTheSameBatchAgainChangesNoFileAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            await sandbox.BuildAsync();

            var targets = sandbox.Chunked().Where(c => c.IsMatchTarget).ToList();

            Apply(sandbox, targets);
            var before = sandbox.Files();
            Apply(sandbox, targets);
            var after = sandbox.Files();

            after.Keys.Order().Should().Equal(before.Keys.Order());

            foreach (var (path, content) in before)
            {
                after[path].Bytes.Should().Equal(content.Bytes, path);
            }
        }
    }
}