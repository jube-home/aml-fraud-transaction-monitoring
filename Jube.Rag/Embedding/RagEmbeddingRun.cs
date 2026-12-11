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

using Jube.Rag.Embedding.Models;

namespace Jube.Rag.Embedding
{
    internal sealed class RagEmbeddingRun(IReadOnlyList<string> texts, IReadOnlyList<List<int>> inputIndexes)
    {
        private readonly Lock gate = new();

        private int stopReason;

        private int consecutiveFailures;

        private int requestCount;

        public IReadOnlyList<string> Texts { get; } = texts;

        public IReadOnlyList<List<int>> InputIndexes { get; } = inputIndexes;

        public float[]?[] Vectors { get; } = new float[texts.Count][];

        public int[] Reasons { get; } = new int[texts.Count];

        public RagEmbeddingWarningCode? StopReason
        {
            get
            {
                var reason = Volatile.Read(ref stopReason);

                return reason == 0 ? null : (RagEmbeddingWarningCode)reason;
            }
        }

        public TimeSpan? RetryAfter { get; private set; }

        public int RequestCount => Volatile.Read(ref requestCount);

        public void Stop(RagEmbeddingWarningCode reason)
        {
            Interlocked.CompareExchange(ref stopReason, (int)reason, 0);
        }

        public void NoteRetryAfter(TimeSpan? retryAfter)
        {
            if (retryAfter is null)
            {
                return;
            }

            lock (gate)
            {
                RetryAfter = RetryAfter is null || retryAfter > RetryAfter ? retryAfter : RetryAfter;
            }
        }

        public void CountRequest()
        {
            Interlocked.Increment(ref requestCount);
        }

        public void Succeeded()
        {
            Interlocked.Exchange(ref consecutiveFailures, 0);
        }

        public int Failed()
        {
            return Interlocked.Increment(ref consecutiveFailures);
        }

        public void Fail(int unit, RagEmbeddingWarningCode reason)
        {
            Reasons[unit] = (int)reason;
        }
    }
}
