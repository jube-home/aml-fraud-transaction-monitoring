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

namespace Jube.Rag.Building
{
    public static class RagCorpusWriteBack
    {
        public static int Apply(string corpusDirectory, string sourcePath,
            IReadOnlyDictionary<string, IReadOnlyList<float>> vectorsByHash)
        {
            var path = Path.Combine(corpusDirectory, RagCorpusPaths.FileFor(sourcePath));

            if (!File.Exists(path))
            {
                return 0;
            }

            var file = RagCorpusCodec.ReadFile(File.ReadAllBytes(path));
            var written = 0;

            foreach (var row in file.Rows.Where(r => r.EmbeddingStateId != (byte)RagEmbeddingState.NotAMatchTarget
                                                     && vectorsByHash.ContainsKey(r.Hash)))
            {
                var vector = vectorsByHash[row.Hash];

                if (vector.Count != file.Dimensions)
                {
                    continue;
                }

                row.Embedding = RagHalfVector.Encode(vector);
                row.EmbeddingStateId = (byte)RagEmbeddingState.Embedded;
                written++;
            }

            if (written > 0)
            {
                RagCorpusFiles.WriteAtomic(path, RagCorpusCodec.WriteFile(file));
            }

            return written;
        }
    }
}
