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
using Jube.Rag.Embedding.Models;

namespace Jube.Test.Rag.Embedding
{
    public static class EmbeddingAssertions
    {
        public static void ShouldBeAlignedWith(this RagEmbeddingResult result, IReadOnlyList<RagEmbeddingInput> inputs)
        {
            result.Items.Select(i => i.Key).Should().Equal(inputs.Select(i => i.Key));

            for (var i = 0; i < inputs.Count; i++)
            {
                var item = result.Items[i];

                switch (item.State)
                {
                    case RagEmbeddingItemState.Embedded:
                        item.Vector.Should().Equal(FakeEmbeddingEngine.VectorFor(inputs[i].Text));
                        item.PendingReason.Should().BeNull();
                        break;
                    case RagEmbeddingItemState.Existing:
                        item.Vector.Should().Equal(inputs[i].ExistingVector);
                        break;
                    case RagEmbeddingItemState.Pending:
                    default:
                        item.Vector.Should().BeNull();
                        item.PendingReason.Should().NotBeNull();
                        break;
                }
            }

            result.Warnings.Sum(w => w.Count).Should().Be(result.PendingCount);
        }
    }
}
