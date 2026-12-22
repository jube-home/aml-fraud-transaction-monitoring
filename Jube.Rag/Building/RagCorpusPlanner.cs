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

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Jube.Rag.Building.Legacy;
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking.Models;

namespace Jube.Rag.Building
{
    internal static class RagCorpusPlanner
    {
        public static List<RagCorpusSourcePlan> Plan(
            IReadOnlyList<RenderedChunk> chunks,
            IReadOnlyDictionary<string, string>? sourceHashes,
            IReadOnlyDictionary<string, HashSet<string>> snapshot,
            HashSet<string> corpusFiles,
            RagCorpusOptions options,
            List<string> unknownIds)
        {
            var groups = chunks
                .GroupBy(c => c.RelativePath, StringComparer.Ordinal)
                .OrderBy(g => g.Key, StringComparer.Ordinal)
                .ToArray();

            var plans = new RagCorpusSourcePlan[groups.Length];
            var parallel = new ParallelOptions { MaxDegreeOfParallelism = options.MaxParallelism };

            Parallel.For(0, groups.Length, parallel, i =>
            {
                var sourceHash = sourceHashes is not null && sourceHashes.TryGetValue(groups[i].Key, out var hash)
                    ? hash
                    : HashOfChunks(groups[i]);

                plans[i] = PlanSource(groups[i].Key, sourceHash, groups[i], snapshot, corpusFiles, options, unknownIds);
            });

            var list = plans.ToList();

            Carry(list, snapshot, corpusFiles, options);

            Parallel.ForEach(list, parallel, plan => plan.Expected = RagCorpusWriter.Encode(plan, options.Dimensions));

            return list;
        }

        public static string HashOfFile(string path)
        {
            using var stream = File.OpenRead(path);

            return Convert.ToHexStringLower(SHA256.HashData(stream));
        }

        private static RagCorpusSourcePlan PlanSource(
            string sourcePath,
            string sourceHash,
            IEnumerable<RenderedChunk> chunks,
            IReadOnlyDictionary<string, HashSet<string>> snapshot,
            HashSet<string> corpusFiles,
            RagCorpusOptions options,
            List<string> unknownIds)
        {
            var file = RagCorpusPaths.FileFor(sourcePath);
            var existing = corpusFiles.Contains(file)
                ? File.ReadAllBytes(Path.Combine(options.CorpusDirectory, file))
                : null;

            var vectors = new Dictionary<string, byte[]>(StringComparer.Ordinal);

            if (existing is not null)
            {
                Collect(existing, options.Dimensions, vectors);
            }

            var legacyDirectory = RagCorpusPaths.DirectoryFor(sourcePath);

            if (snapshot.TryGetValue(legacyDirectory, out var legacyNames) &&
                RagLegacyCorpus.IsLegacyDirectory(legacyNames))
            {
                RagLegacyCorpus.ReadVectors(Path.Combine(options.CorpusDirectory, legacyDirectory), legacyNames,
                    options.Dimensions, vectors);
            }

            var routingDomainId = RagRoutingDomainRules.Resolve(sourcePath);
            var rows = new List<RagPayloadRow>();
            var reused = 0;

            foreach (var chunk in chunks.OrderBy(c => c.StartLine).ThenBy(c => c.EndLine)
                         .ThenBy(c => c.Hash, StringComparer.Ordinal))
            {
                var row = RagCorpusWriter.Row(chunk, routingDomainId, unknownIds);

                if (chunk.IsMatchTarget && vectors.Remove(chunk.Hash, out var vector))
                {
                    row.Embedding = vector;
                    row.EmbeddingStateId = (byte)RagEmbeddingState.Embedded;
                    reused++;
                }

                rows.Add(row);
            }

            return new RagCorpusSourcePlan(sourcePath, file, sourceHash, existing, rows, vectors, reused);
        }

        private static void Carry(
            List<RagCorpusSourcePlan> plans,
            IReadOnlyDictionary<string, HashSet<string>> snapshot,
            HashSet<string> corpusFiles,
            RagCorpusOptions options)
        {
            if (!plans.Any(p => p.Rows.Any(r => r.EmbeddingStateId == (byte)RagEmbeddingState.Pending)))
            {
                return;
            }

            var carried = new ConcurrentDictionary<string, byte[]>(StringComparer.Ordinal);

            foreach (var (hash, vector) in plans.SelectMany(p => p.Leftovers))
            {
                carried.TryAdd(hash, vector);
            }

            var planned = new HashSet<string>(plans.Select(p => p.File), StringComparer.Ordinal);
            var plannedDirectories = new HashSet<string>(plans.Select(p => RagCorpusPaths.DirectoryFor(p.SourcePath)),
                StringComparer.Ordinal);
            var parallel = new ParallelOptions { MaxDegreeOfParallelism = options.MaxParallelism };

            Parallel.ForEach(corpusFiles.Where(f => !planned.Contains(f)), parallel, file =>
            {
                var found = new Dictionary<string, byte[]>(StringComparer.Ordinal);

                Collect(File.ReadAllBytes(Path.Combine(options.CorpusDirectory, file)), options.Dimensions, found);

                foreach (var (hash, vector) in found)
                {
                    carried.TryAdd(hash, vector);
                }
            });

            Parallel.ForEach(snapshot.Where(d => !plannedDirectories.Contains(d.Key)
                                                 && RagLegacyCorpus.IsLegacyDirectory(d.Value)), parallel, directory =>
            {
                var found = new Dictionary<string, byte[]>(StringComparer.Ordinal);

                RagLegacyCorpus.ReadVectors(Path.Combine(options.CorpusDirectory, directory.Key), directory.Value,
                    options.Dimensions, found);

                foreach (var (hash, vector) in found)
                {
                    carried.TryAdd(hash, vector);
                }
            });

            foreach (var plan in plans)
            {
                foreach (var row in plan.Rows.Where(r => r.EmbeddingStateId == (byte)RagEmbeddingState.Pending))
                {
                    if (!carried.TryGetValue(row.Hash, out var vector))
                    {
                        continue;
                    }

                    row.Embedding = vector;
                    row.EmbeddingStateId = (byte)RagEmbeddingState.Embedded;
                    plan.Carried++;
                }
            }
        }

        private static void Collect(byte[] bytes, int dimensions, Dictionary<string, byte[]> into)
        {
            RagCorpusSourceFile file;

            try
            {
                file = RagCorpusCodec.ReadFile(bytes);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                return;
            }

            if (file.Dimensions != dimensions)
            {
                return;
            }

            foreach (var row in file.Rows.Where(r => r.EmbeddingStateId == (byte)RagEmbeddingState.Embedded
                                                     && RagHalfVector.IsUsable(r.Embedding, dimensions)))
            {
                into[row.Hash] = row.Embedding!;
            }
        }

        private static string HashOfChunks(IEnumerable<RenderedChunk> chunks)
        {
            var joined = string.Join("\n", chunks.OrderBy(c => c.StartLine).ThenBy(c => c.Hash, StringComparer.Ordinal)
                .Select(c => c.Hash));

            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(joined)));
        }
    }
}