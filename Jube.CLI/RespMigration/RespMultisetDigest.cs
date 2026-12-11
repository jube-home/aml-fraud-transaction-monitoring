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

namespace Jube.CLI.RespMigration
{
    using System.Buffers.Binary;
    using System.Security.Cryptography;

    public sealed class RespMultisetDigest
    {
        private readonly Lock gate = new();
        private readonly byte[] sum = new byte[32];
        private long count;

        public long Count
        {
            get
            {
                lock (gate)
                {
                    return count;
                }
            }
        }

        public void Add(byte[] itemDigest)
        {
            lock (gate)
            {
                var carry = 0;

                for (var i = 0; i < sum.Length; i++)
                {
                    var total = sum[i] + itemDigest[i] + carry;
                    sum[i] = (byte)total;
                    carry = total >> 8;
                }

                count++;
            }
        }

        public byte[] Finish(byte tag)
        {
            lock (gate)
            {
                Span<byte> buffer = stackalloc byte[1 + 8 + 32];
                buffer[0] = tag;
                BinaryPrimitives.WriteInt64LittleEndian(buffer.Slice(1, 8), count);
                sum.CopyTo(buffer[9..]);

                return SHA256.HashData(buffer);
            }
        }

        public string FinishHex(byte tag)
        {
            return Convert.ToHexString(Finish(tag)).ToLowerInvariant();
        }
    }
}
