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

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Jube.Rag.Building
{
    public static class RagCorpusDigest
    {
        public static string Compute(string corpusDirectory)
        {
            var files = RagCorpusFiles.CorpusFiles(RagCorpusFiles.Snapshot(corpusDirectory))
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToArray();

            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            Span<byte> length = stackalloc byte[8];

            foreach (var batch in files.Chunk(512))
            {
                var contents = new byte[batch.Length][];

                Parallel.For(0, batch.Length, i =>
                {
                    contents[i] = File.ReadAllBytes(Path.Combine(corpusDirectory, batch[i]));
                });

                for (var i = 0; i < batch.Length; i++)
                {
                    var path = Encoding.UTF8.GetBytes(batch[i]);

                    BinaryPrimitives.WriteInt64LittleEndian(length, path.Length);
                    hash.AppendData(length);
                    hash.AppendData(path);

                    BinaryPrimitives.WriteInt64LittleEndian(length, contents[i].Length);
                    hash.AppendData(length);
                    hash.AppendData(contents[i]);
                }
            }

            return Convert.ToHexStringLower(hash.GetHashAndReset());
        }
    }
}
