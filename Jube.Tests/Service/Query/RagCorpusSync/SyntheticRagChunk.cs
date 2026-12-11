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
using Jube.Rag.Building.Models;
using Jube.Rag.Chunking;

namespace Jube.Test.Service.Query.RagCorpusSync
{
    internal sealed class SyntheticRagChunk(string source, string content, RagEmbeddingState state, float[]? vector)
    {
        public const int Dimensions = 1024;

        public string Source { get; } = source;

        public string Content { get; set; } = content;

        public string Hash => Hashing.Md5Hex(Content);

        public RagEmbeddingState State { get; set; } = state;

        public float[]? Vector { get; set; } = vector;

        public string? Parent { get; set; }

        public int Start { get; set; } = 1;

        public int End { get; set; } = 1;

        public byte Category { get; set; } = 1;

        public byte Kind { get; set; } = 3;

        public byte? RoutingDomainId { get; set; }

        public string? SourceRoute { get; set; } = "Pasture > Cud";

        public string QualifiedName => $"{Source}#{Start}";

        public static float[] VectorFor(int seed)
        {
            var vector = new float[Dimensions];

            for (var i = 0; i < vector.Length; i++)
            {
                vector[i] = (float)(Half)MathF.Sin(seed * 0.37f + i * 0.011f);
            }

            return vector;
        }
    }
}
