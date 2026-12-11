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

namespace Jube.Rag.Building
{
    public static class RagHalfVector
    {
        public static byte[] Encode(IReadOnlyList<float> vector)
        {
            var bytes = new byte[vector.Count * 2];

            for (var i = 0; i < vector.Count; i++)
            {
                BinaryPrimitives.WriteHalfLittleEndian(bytes.AsSpan(i * 2), (Half)vector[i]);
            }

            return bytes;
        }

        public static float[] Decode(byte[] bytes)
        {
            if (bytes.Length % 2 != 0)
            {
                throw new InvalidDataException("A half precision vector has an odd number of bytes.");
            }

            var vector = new float[bytes.Length / 2];

            for (var i = 0; i < vector.Length; i++)
            {
                vector[i] = (float)BinaryPrimitives.ReadHalfLittleEndian(bytes.AsSpan(i * 2));
            }

            return vector;
        }

        public static bool IsUsable(byte[]? bytes, int dimensions)
        {
            if (bytes is null || bytes.Length != dimensions * 2)
            {
                return false;
            }

            for (var i = 0; i < dimensions; i++)
            {
                if (!Half.IsFinite(BinaryPrimitives.ReadHalfLittleEndian(bytes.AsSpan(i * 2))))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
