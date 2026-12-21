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

using Jube.Rag.Building.Models;
using Jube.Rag.Chunking.Models;

namespace Jube.Rag.Building
{
    internal static class RagCorpusWriter
    {
        public const int SourceRouteLength = 1024;

        public static RagPayloadRow Row(RenderedChunk chunk, byte? routingDomainId, List<string> unknownIds)
        {
            return new RagPayloadRow
            {
                Hash = chunk.Hash,
                ParentHash = chunk.ParentHash,
                CategoryId = Resolve(RagChunkIds.TryCategory(chunk.Category, out var category), category, unknownIds,
                    "category", chunk.Category, chunk.Hash),
                KindId = Resolve(RagChunkIds.TryKind(chunk.Kind, out var kind), kind, unknownIds, "kind", chunk.Kind,
                    chunk.Hash),
                RoutingDomainId = routingDomainId,
                SourceRoute = Route(chunk.Context),
                StartLine = chunk.StartLine,
                EndLine = chunk.EndLine,
                QualifiedName = chunk.QualifiedName,
                Content = chunk.Markdown,
                EmbeddingStateId =
                    (byte)(chunk.IsMatchTarget ? RagEmbeddingState.Pending : RagEmbeddingState.NotAMatchTarget)
            };
        }

        public static byte[] Encode(RagCorpusSourcePlan plan, int dimensions)
        {
            return RagCorpusCodec.WriteFile(new RagCorpusSourceFile
            {
                FormatVersion = RagCorpusCodec.FormatVersion,
                SourceFile = plan.SourcePath,
                SourceHash = plan.SourceHash,
                Dimensions = dimensions,
                Rows = plan.Rows
            });
        }

        private static string? Route(string? context)
        {
            if (string.IsNullOrWhiteSpace(context))
            {
                return null;
            }

            return context.Length <= SourceRouteLength ? context : context[..SourceRouteLength];
        }

        private static byte Resolve(bool known, byte id, List<string> unknownIds, string field, string value,
            string hash)
        {
            if (known)
            {
                return id;
            }

            lock (unknownIds)
            {
                unknownIds.Add($"chunk {hash} has {field} \"{value}\", which is not a known id; written as Unknown.");
            }

            return 0;
        }
    }
}