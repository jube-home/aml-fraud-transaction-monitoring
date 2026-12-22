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

using System.Diagnostics;
using Jube.Rag.Building.Models;
using Jube.Rag.Embedding;
using Jube.Rag.Embedding.Interfaces;
using Jube.Rag.Embedding.Models;
using Jube.Rag.Reading;
using Jube.Rag.Reading.Models;

namespace Jube.Rag.Building
{
    public sealed class RagCorpusEmbedder(
        string corpusDirectory,
        IRagEmbeddingClient client,
        Action<string> say,
        int sliceSize = 512) : IDisposable
    {
        private readonly SemaphoreSlim gate = new(1, 1);

        private readonly HashSet<string> written = new(StringComparer.Ordinal);

        private int embedded;

        public async Task<RagCorpusEmbedReport> RunAsync(CancellationToken token)
        {
            var watch = Stopwatch.StartNew();

            var pending = RagCorpusReader.Load(corpusDirectory, token: token).Entries
                .Where(e => e.State == RagEmbeddingState.Pending)
                .ToList();

            if (pending.Count == 0)
            {
                say("Every chunk searched by meaning already has a vector; nothing is sent to the embedding engine.");

                return new RagCorpusEmbedReport(0, 0, 0, null, watch.Elapsed);
            }

            say(
                $"Embedding {pending.Count} pending chunks in slices of {Math.Max(1, sliceSize)}; each answered request is written into its corpus file at once, so a run that stops is resumed by running it again.");

            var requests = 0;
            RagEmbeddingWarningCode? stop = null;

            foreach (var slice in pending.Chunk(Math.Max(1, sliceSize)))
            {
                token.ThrowIfCancellationRequested();

                var entries = slice.ToDictionary(e => e.Hash, StringComparer.Ordinal);

                var inputs = RagCorpusReader.ReadChunks(corpusDirectory, slice, token)
                    .Select(chunk => new RagEmbeddingInput(chunk.Hash, chunk.Content ?? ""))
                    .ToArray();

                var before = Volatile.Read(ref embedded);

                var result = await client.EmbedAsync(inputs,
                    (items, _) => StoreAsync(items, entries), token).ConfigureAwait(false);

                await StoreAsync(result.Items, entries).ConfigureAwait(false);

                requests += result.RequestCount;

                var reasons = result.Items
                    .Where(i => i is { State: RagEmbeddingItemState.Pending, PendingReason: not null })
                    .Select(i => i.PendingReason!.Value)
                    .ToList();

                Progress(pending.Count, requests, watch.Elapsed);

                token.ThrowIfCancellationRequested();

                if (reasons.Any(IsFatal))
                {
                    stop = reasons.First(IsFatal);

                    break;
                }

                if (Volatile.Read(ref embedded) != before || reasons.Count <= 0)
                {
                    continue;
                }

                stop = reasons[0];

                break;
            }

            return new RagCorpusEmbedReport(pending.Count, Volatile.Read(ref embedded), requests, stop, watch.Elapsed);
        }

        public void Dispose()
        {
            gate.Dispose();
        }

        private static bool IsFatal(RagEmbeddingWarningCode code)
        {
            return code is RagEmbeddingWarningCode.NotConfigured or RagEmbeddingWarningCode.Unauthorized;
        }

        private void Progress(int planned, int requests, TimeSpan elapsed)
        {
            var done = Volatile.Read(ref embedded);
            var rate = elapsed.TotalSeconds > 0 ? done / elapsed.TotalSeconds : 0;
            var remaining =
                rate > 0 ? TimeSpan.FromSeconds((planned - done) / rate).ToString(@"hh\:mm\:ss") : "unknown";

            say(
                $@"embedded {done} of {planned} ({100.0 * done / planned:F1}%), {rate:F1} per second, elapsed {elapsed:hh\:mm\:ss}, remaining about {remaining}; {requests} requests.");
        }

        private async Task StoreAsync(IEnumerable<RagEmbeddingItem> items,
            Dictionary<string, RagCorpusEntry> entries)
        {
            await gate.WaitAsync(CancellationToken.None).ConfigureAwait(false);

            try
            {
                var fresh = items
                    .Where(i => i.State == RagEmbeddingItemState.Embedded
                                && entries.ContainsKey(i.Key)
                                && RagEmbeddingText.IsUsableVector(i.Vector, RagCorpusReader.VectorDimensions)
                                && !written.Contains(i.Key))
                    .ToList();

                if (fresh.Count == 0)
                {
                    return;
                }

                using (await RagCorpusLock
                           .AcquireAsync(corpusDirectory, TimeSpan.FromMinutes(2), CancellationToken.None)
                           .ConfigureAwait(false))
                {
                    foreach (var source in fresh.GroupBy(i => entries[i.Key].SourceFile, StringComparer.Ordinal))
                    {
                        var count = RagCorpusWriteBack.Apply(corpusDirectory, source.Key,
                            source.ToDictionary(i => i.Key, i => i.Vector!, StringComparer.Ordinal));

                        Interlocked.Add(ref embedded, count);
                    }
                }

                foreach (var item in fresh)
                {
                    written.Add(item.Key);
                }
            }
            finally
            {
                gate.Release();
            }
        }
    }
}