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
using System.Security.Cryptography;
using System.Text;
using Jube.Rag.Building;
using Jube.Rag.Building.Models;

namespace Jube.Test.Service.Query.RagCorpusSync
{
// ReSharper disable MemberCanBeMadeStatic.Global, MemberCanBeMadeStatic.Local
    internal sealed class SyntheticRagCorpus : IDisposable
    {
        private readonly List<SyntheticRagChunk> chunks = [];
        private int next;

        public SyntheticRagCorpus()
        {
            Directory = Path.Combine(Path.GetTempPath(), "jube-rag-sync-" + Guid.NewGuid());
            System.IO.Directory.CreateDirectory(Directory);
        }

        public string Directory { get; }

        public IReadOnlyList<SyntheticRagChunk> Chunks => chunks;

        public SyntheticRagChunk Add(string source, RagEmbeddingState state = RagEmbeddingState.Embedded,
            string? content = null, string? parent = null)
        {
            next++;

            var chunk = new SyntheticRagChunk(source,
                content ?? $"Chunk number {next} of {source}, about pasture and the cud.",
                state, state == RagEmbeddingState.Embedded ? SyntheticRagChunk.VectorFor(next) : null)
            {
                Parent = parent,
                Start = next,
                End = next + 3
            };

            chunks.Add(chunk);

            return chunk;
        }

        public static SyntheticRagCorpus Standard(int sources = 3, int perSource = 4, bool pending = true)
        {
            var corpus = new SyntheticRagCorpus();

            for (var s = 0; s < sources; s++)
            {
                SyntheticRagChunk? page = null;

                for (var c = 0; c < perSource; c++)
                {
                    var state = c == 0 ? RagEmbeddingState.NotAMatchTarget
                        : c % 3 == 0 && pending ? RagEmbeddingState.Pending
                        : RagEmbeddingState.Embedded;

                    var chunk = corpus.Add($"docs/Area{s}/page{s}.md", state, parent: page?.Hash);

                    page ??= chunk;
                }
            }

            return corpus;
        }

        public void Remove(SyntheticRagChunk chunk)
        {
            chunks.Remove(chunk);
        }

        public void Embed(SyntheticRagChunk chunk)
        {
            chunk.Vector = SyntheticRagChunk.VectorFor(Math.Abs(chunk.Hash.GetHashCode()) % 1000 + 5000);
            chunk.State = RagEmbeddingState.Embedded;
        }

        public void Write()
        {
            foreach (var directory in System.IO.Directory.EnumerateDirectories(Directory))
            {
                System.IO.Directory.Delete(directory, true);
            }

            foreach (var file in System.IO.Directory.EnumerateFiles(Directory))
            {
                File.Delete(file);
            }

            foreach (var source in chunks.Select(c => c.Source).Distinct(StringComparer.Ordinal))
            {
                var path = FilePath(source);
                System.IO.Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                RagCorpusFiles.WriteAtomic(path, RagCorpusCodec.WriteFile(SourceFile(source)));
            }
        }

        public RagCorpusSourceFile SourceFile(string source)
        {
            return new RagCorpusSourceFile
            {
                FormatVersion = RagCorpusCodec.FormatVersion,
                SourceFile = source,
                SourceHash = SourceHashOf(source),
                Dimensions = SyntheticRagChunk.Dimensions,
                Rows =
                [
                    .. chunks.Where(c => c.Source == source).OrderBy(c => c.Start).Select(c => new RagPayloadRow
                    {
                        Hash = c.Hash,
                        ParentHash = c.Parent,
                        CategoryId = c.Category,
                        KindId = c.Kind,
                        RoutingDomainId = c.RoutingDomainId,
                        SourceRoute = c.SourceRoute,
                        StartLine = c.Start,
                        EndLine = c.End,
                        QualifiedName = c.QualifiedName,
                        Content = c.Content,
                        EmbeddingStateId = (byte)c.State,
                        Embedding = c.State == RagEmbeddingState.Embedded ? RagHalfVector.Encode(c.Vector!) : null
                    })
                ]
            };
        }

        public string SourceHashOf(string source)
        {
            var joined = string.Join("\n", chunks.Where(c => c.Source == source).Select(c => c.Hash)
                .Order(StringComparer.Ordinal));

            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(joined)));
        }

        public string Digest()
        {
            return RagCorpusDigest.Compute(Directory);
        }

        public string FilePath(string source)
        {
            return Path.Combine(Directory, RagCorpusPaths.FileFor(source));
        }

        public RagCorpusSourceFile Read(string source)
        {
            return RagCorpusCodec.ReadFile(File.ReadAllBytes(FilePath(source)));
        }

        public RagPayloadRow Row(SyntheticRagChunk chunk)
        {
            return Read(chunk.Source).Rows.Single(r => r.Hash == chunk.Hash);
        }

        public void Rewrite(string source, Action<RagCorpusSourceFile> change)
        {
            var file = Read(source);
            change(file);
            File.WriteAllBytes(FilePath(source), RagCorpusCodec.WriteFile(file));
        }

        public void Dispose()
        {
            if (System.IO.Directory.Exists(Directory))
            {
                System.IO.Directory.Delete(Directory, true);
            }
        }
    }
}
// ReSharper restore MemberCanBeMadeStatic.Local, MemberCanBeMadeStatic.Global