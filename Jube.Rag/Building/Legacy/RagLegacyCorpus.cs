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

using Jube.Rag.Building.Legacy.Models;
using MessagePack;

namespace Jube.Rag.Building.Legacy
{
    internal static class RagLegacyCorpus
    {
        public const string IndexFileName = "index.msgpack";

        private static readonly MessagePackSerializerOptions format =
            MessagePackSerializerOptions.Standard.WithCompression(MessagePackCompression.Lz4Block);

        public static bool IsLegacyDirectory(HashSet<string> names)
        {
            return names.Contains(IndexFileName);
        }

        public static IEnumerable<string> FileNames(HashSet<string> names)
        {
            return names.Where(name => name == IndexFileName || IsChunkFileName(name)
                                                             || name.EndsWith(RagCorpusPaths.TemporaryFileExtension,
                                                                 StringComparison.Ordinal));
        }

        public static void ReadVectors(string directoryPath, HashSet<string> names, int dimensions,
            IDictionary<string, byte[]> into)
        {
            foreach (var name in names.Where(IsChunkFileName))
            {
                try
                {
                    var row = MessagePackSerializer.Deserialize<RagLegacyChunkRow>(
                        File.ReadAllBytes(Path.Join(directoryPath, name)), format);

                    if (row.Embedding is { } vector && vector.Length == dimensions && vector.All(float.IsFinite)
                        && name.StartsWith(row.Hash, StringComparison.Ordinal))
                    {
                        into[row.Hash] = RagHalfVector.Encode(vector);
                    }
                }
                // codeql[cs/empty-catch-block]
                catch (Exception exception) when (exception is not OutOfMemoryException)
                {
                }
            }
        }

        private static bool IsChunkFileName(string name)
        {
            return name.Length == 32 + RagCorpusPaths.FileExtension.Length
                   && name.EndsWith(RagCorpusPaths.FileExtension, StringComparison.Ordinal)
                   && RagCorpusPaths.IsHash(name[..32]);
        }
    }
}