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
using FluentAssertions;
using Jube.Rag.Building.Models;

namespace Jube.Test.Service.Query.RagCorpusSync
{
    internal static class RagCorpusSyncAssertions
    {
        public static void LiveRowsEqualTheCorpus(IReadOnlyDictionary<string, RagChunkRow> rows,
            SyntheticRagCorpus corpus)
        {
            var live = rows.Values.Where(r => r.Deleted == 0).ToList();

            live.Select(r => r.Hash).Should().BeEquivalentTo(corpus.Chunks.Select(c => c.Hash));

            foreach (var chunk in corpus.Chunks)
            {
                var row = rows[chunk.Hash];

                row.ParentHash.Should().Be(chunk.Parent, "the parent of {0}", chunk.Hash);
                row.SourceFile.Should().Be(chunk.Source);
                row.StartLine.Should().Be(chunk.Start);
                row.EndLine.Should().Be(chunk.End);
                row.SourceRoute.Should().Be(chunk.SourceRoute);
                row.SourceHash.Should().Be(corpus.SourceHashOf(chunk.Source));
                row.RoutingDomainId.Should().Be(chunk.RoutingDomainId);

                if (chunk.State == RagEmbeddingState.Embedded)
                {
                    row.Embedding.Should().NotBeNull("{0} has a vector in the corpus", chunk.Hash);
                }
            }
        }

        public static void NothingWasWritten(IReadOnlyDictionary<string, RagChunkRow> before,
            IReadOnlyDictionary<string, RagChunkRow> after)
        {
            after.Keys.Should().BeEquivalentTo(before.Keys);

            foreach (var (hash, row) in before)
            {
                after[hash].Xmin.Should().Be(row.Xmin, "row {0} must not be rewritten", hash);
            }
        }
    }
}
