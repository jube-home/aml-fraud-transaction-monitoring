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
using System.Globalization;
using System.Text;
using Jube.Rag.Building;
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking;
using Jube.Rag.Reading.Exceptions;
using Jube.Rag.Reading.Models;

namespace Jube.Rag.Reading
{
    public static class RagCorpusReader
    {
        public const int VectorDimensions = 1024;

        public static RagCorpusSnapshot Load(string corpusDirectory, Action<int, int>? fileRead = null,
            CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(corpusDirectory) || !Directory.Exists(corpusDirectory))
            {
                throw new RagCorpusException(RagCorpusProblem.Missing, corpusDirectory);
            }

            var files = RagCorpusFiles.CorpusFiles(RagCorpusFiles.Snapshot(corpusDirectory))
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToArray();

            if (files.Length == 0)
            {
                throw new RagCorpusException(RagCorpusProblem.Missing, corpusDirectory);
            }

            fileRead?.Invoke(files.Length, 0);

            var perFile = new List<RagCorpusEntry>[files.Length];
            var failures = new ConcurrentQueue<RagCorpusException>();
            var read = 0;

            Parallel.For(0, files.Length, new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount),
                CancellationToken = token
            }, i =>
            {
                var path = Path.Combine(corpusDirectory, files[i]);

                try
                {
                    perFile[i] = Entries(files[i], Open(path));
                }
                catch (RagCorpusException ex)
                {
                    failures.Enqueue(ex);
                }

                fileRead?.Invoke(files.Length, Interlocked.Increment(ref read));
            });

            if (failures.TryPeek(out _))
            {
                throw failures.OrderBy(f => f.Path, StringComparer.Ordinal).First();
            }

            var entries = new List<RagCorpusEntry>();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            for (var i = 0; i < files.Length; i++)
            {
                foreach (var entry in perFile[i])
                {
                    if (!seen.Add(entry.Hash))
                    {
                        throw new RagCorpusException(RagCorpusProblem.DuplicateHash,
                            Path.Combine(corpusDirectory, files[i]));
                    }

                    entries.Add(entry);
                }
            }

            return new RagCorpusSnapshot(corpusDirectory, files.Length, entries,
                entries.Count(e => e.State == RagEmbeddingState.Pending));
        }

        public static RagCorpusChunk ReadChunk(string corpusDirectory, RagCorpusEntry entry)
        {
            return ReadChunks(corpusDirectory, [entry])[0];
        }

        public static RagCorpusChunk[] ReadChunks(string corpusDirectory, IReadOnlyList<RagCorpusEntry> entries,
            CancellationToken token = default)
        {
            var result = new RagCorpusChunk[entries.Count];
            var groups = Enumerable.Range(0, entries.Count)
                .GroupBy(i => entries[i].File, StringComparer.Ordinal)
                .ToArray();

            Parallel.ForEach(groups, new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount),
                CancellationToken = token
            }, group =>
            {
                var path = Path.Combine(corpusDirectory, group.Key);
                var rows = Open(path).Rows.ToDictionary(r => r.Hash, StringComparer.Ordinal);

                foreach (var i in group)
                {
                    if (!rows.TryGetValue(entries[i].Hash, out var row))
                    {
                        throw new RagCorpusException(RagCorpusProblem.ChunkInvalid, path);
                    }

                    result[i] = new RagCorpusChunk(row.Hash, row.CategoryId, row.KindId, row.QualifiedName, row.Content,
                        row.EmbeddingStateId == (byte)RagEmbeddingState.Embedded
                            ? RagHalfVector.Decode(row.Embedding!)
                            : null);
                }
            });

            return result;
        }

        public static string VectorText(float[] vector)
        {
            var text = new StringBuilder(vector.Length * 11 + 2);

            text.Append('[');

            for (var i = 0; i < vector.Length; i++)
            {
                if (i > 0)
                {
                    text.Append(',');
                }

                text.Append(vector[i].ToString("R", CultureInfo.InvariantCulture));
            }

            text.Append(']');

            return text.ToString();
        }

        private static RagCorpusSourceFile Open(string path)
        {
            byte[] bytes;

            try
            {
                bytes = File.ReadAllBytes(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new RagCorpusException(RagCorpusProblem.FileUnreadable, path, ex);
            }

            try
            {
                return RagCorpusCodec.ReadFile(bytes);
            }
            catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
            {
                throw new RagCorpusException(RagCorpusProblem.FileUnreadable, path, ex);
            }
        }

        private static List<RagCorpusEntry> Entries(string file, RagCorpusSourceFile source)
        {
            if (source.Dimensions != VectorDimensions
                || !string.Equals(RagCorpusPaths.FileFor(source.SourceFile), file, StringComparison.Ordinal))
            {
                throw new RagCorpusException(RagCorpusProblem.FileUnreadable, file);
            }

            var entries = new List<RagCorpusEntry>(source.Rows.Count);

            foreach (var row in source.Rows)
            {
                var state = (RagEmbeddingState)row.EmbeddingStateId;
                var hasVector = row.Embedding is { Length: > 0 };

                if (!RagCorpusPaths.IsHash(row.Hash)
                    || !Enum.IsDefined(state)
                    || !string.Equals(Hashing.Md5Hex(row.Content ?? ""), row.Hash, StringComparison.Ordinal)
                    || hasVector != (state == RagEmbeddingState.Embedded)
                    || (hasVector && !RagHalfVector.IsUsable(row.Embedding, VectorDimensions)))
                {
                    throw new RagCorpusException(RagCorpusProblem.ChunkInvalid, file);
                }

                entries.Add(new RagCorpusEntry(row.Hash, row.ParentHash, source.SourceFile, row.StartLine, row.EndLine,
                    state, file, row.RoutingDomainId, row.SourceRoute, source.SourceHash));
            }

            return entries;
        }
    }
}
