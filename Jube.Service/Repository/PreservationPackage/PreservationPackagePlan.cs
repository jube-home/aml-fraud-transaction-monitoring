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

using System.Security.Cryptography;
using Jube.Service.Repository.PreservationPackage.Models;

namespace Jube.Service.Repository.PreservationPackage
{
    internal static class PreservationPackagePlan
    {
        private const int MaximumFileNameCharacters = 256;

        public static int ChunkCount(long sizeBytes, int chunkBytes)
        {
            return (int)((sizeBytes + chunkBytes - 1) / chunkBytes);
        }

        public static int ChunkLength(long sizeBytes, int chunkBytes, int sequence)
        {
            if (sequence < 0 || sequence >= ChunkCount(sizeBytes, chunkBytes))
            {
                return 0;
            }

            return (int)Math.Min(chunkBytes, sizeBytes - (long)sequence * chunkBytes);
        }

        public static PreservationChunkAcceptance Accept(int sequence, int receivedChunks, string sha256,
            string? storedSha256)
        {
            if (sequence == receivedChunks)
            {
                return PreservationChunkAcceptance.Next;
            }

            return sequence >= 0 && sequence == receivedChunks - 1 &&
                   string.Equals(sha256, storedSha256, StringComparison.Ordinal)
                ? PreservationChunkAcceptance.Repeat
                : PreservationChunkAcceptance.OutOfSequence;
        }

        public static string Sha256Of(ReadOnlySpan<byte> content)
        {
            return Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();
        }

        public static string FileName(string? fileName)
        {
            var name = (fileName ?? string.Empty).Replace('\\', '/');
            name = name[(name.LastIndexOf('/') + 1)..];
            name = new string([.. name.Where(c => !char.IsControl(c))]);

            return name.Length > MaximumFileNameCharacters ? name[..MaximumFileNameCharacters] : name;
        }
    }
}
