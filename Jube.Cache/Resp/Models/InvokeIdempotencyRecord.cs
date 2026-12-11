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

namespace Jube.Cache.Resp.Models
{
    public readonly record struct InvokeIdempotencyRecord(
        Guid EntityAnalysisModelInstanceEntryGuid,
        InvokeIdempotencyState State,
        long ClaimedAtUnixTimeMilliseconds,
        string IdempotencyKeyHash = null)
    {
        public const int Length = 25;
        public const int KeyHashLength = 32;

        public byte[] ToBytes()
        {
            var keyHash = IdempotencyKeyHash == null ? [] : Convert.FromHexString(IdempotencyKeyHash);
            var bytes = new byte[Length + keyHash.Length];

            EntityAnalysisModelInstanceEntryGuid.TryWriteBytes(bytes.AsSpan(0, 16));
            bytes[16] = (byte)State;
            BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(17, 8), ClaimedAtUnixTimeMilliseconds);
            keyHash.CopyTo(bytes.AsSpan(Length));

            return bytes;
        }

        public static bool TryParse(byte[] bytes, out InvokeIdempotencyRecord record)
        {
            if (bytes is not ({ Length: Length } or { Length: Length + KeyHashLength })
                || !Enum.IsDefined((InvokeIdempotencyState)bytes[16]))
            {
                record = default;

                return false;
            }

            record = new InvokeIdempotencyRecord(new Guid(bytes.AsSpan(0, 16)),
                (InvokeIdempotencyState)bytes[16],
                BinaryPrimitives.ReadInt64LittleEndian(bytes.AsSpan(17, 8)),
                bytes.Length == Length ? null : Convert.ToHexString(bytes.AsSpan(Length, KeyHashLength)));

            return true;
        }
    }
}
