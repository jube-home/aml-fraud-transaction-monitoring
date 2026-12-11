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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Rag.Embedding.Interfaces;
using Jube.Rag.Embedding.Models;

namespace Jube.Test.Rag.Building
{
    public sealed class StubRagEmbeddingClient(
        Func<int, RagEmbeddingInput, RagEmbeddingItem>? answer = null,
        bool throughBatch = false) : IRagEmbeddingClient
    {
        private int calls;

        public ConcurrentQueue<IReadOnlyList<string>> Sent { get; } = new();

        public int CallCount => Volatile.Read(ref calls);

        public IReadOnlyList<string> SentKeys => [.. Sent.SelectMany(s => s)];

        public static float[] VectorFor(string key)
        {
            return RagTestVectors.Vector(key.Aggregate(17, (hash, c) => unchecked(hash * 31 + c)));
        }

        public static RagEmbeddingItem EmbeddedItem(RagEmbeddingInput input)
        {
            return new RagEmbeddingItem(input.Key, RagEmbeddingItemState.Embedded, VectorFor(input.Key), null);
        }

        public static RagEmbeddingItem PendingItem(RagEmbeddingInput input, RagEmbeddingWarningCode code)
        {
            return new RagEmbeddingItem(input.Key, RagEmbeddingItemState.Pending, null, code);
        }

        public static StubRagEmbeddingClient FirstCallsThen(int answered, RagEmbeddingWarningCode code)
        {
            return new StubRagEmbeddingClient((call, input) =>
                call <= answered ? EmbeddedItem(input) : PendingItem(input, code));
        }

        public async Task<RagEmbeddingResult> EmbedAsync(IReadOnlyList<RagEmbeddingInput> inputs,
            Func<IReadOnlyList<RagEmbeddingItem>, CancellationToken, Task>? onBatch = null,
            CancellationToken cancellationToken = default)
        {
            var call = Interlocked.Increment(ref calls);

            Sent.Enqueue([.. inputs.Select(i => i.Key)]);

            var items = inputs.Select(i => answer is null ? EmbeddedItem(i) : answer(call, i)).ToList();

            if (!throughBatch || onBatch is null)
            {
                return new RagEmbeddingResult(items, [], 1, false);
            }

            var embedded = items.Where(i => i.State == RagEmbeddingItemState.Embedded).ToList();

            if (embedded.Count > 0)
            {
                await onBatch(embedded, cancellationToken);
            }

            return new RagEmbeddingResult(items, [], 1, false);
        }
    }
}
