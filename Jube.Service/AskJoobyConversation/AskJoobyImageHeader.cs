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

namespace Jube.Service.AskJoobyConversation
{
    public static class AskJoobyImageHeader
    {
        private const int MaxJpegSegments = 512;

        public static bool TryRead(ReadOnlySpan<byte> content, out int width, out int height)
        {
            width = 0;
            height = 0;

            var read = TryReadPng(content, out width, out height)
                       || TryReadGif(content, out width, out height)
                       || TryReadJpeg(content, out width, out height)
                       || TryReadWebp(content, out width, out height);

            return read && width > 0 && height > 0;
        }

        private static bool TryReadPng(ReadOnlySpan<byte> content, out int width, out int height)
        {
            width = 0;
            height = 0;

            ReadOnlySpan<byte> signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

            if (content.Length < 24 || !content.StartsWith(signature) || !content.Slice(12, 4).SequenceEqual("IHDR"u8))
            {
                return false;
            }

            width = BinaryPrimitives.ReadInt32BigEndian(content.Slice(16, 4));
            height = BinaryPrimitives.ReadInt32BigEndian(content.Slice(20, 4));

            return true;
        }

        private static bool TryReadGif(ReadOnlySpan<byte> content, out int width, out int height)
        {
            width = 0;
            height = 0;

            if (content.Length < 10 || (!content.StartsWith("GIF87a"u8) && !content.StartsWith("GIF89a"u8)))
            {
                return false;
            }

            width = BinaryPrimitives.ReadUInt16LittleEndian(content.Slice(6, 2));
            height = BinaryPrimitives.ReadUInt16LittleEndian(content.Slice(8, 2));

            return true;
        }

        private static bool TryReadJpeg(ReadOnlySpan<byte> content, out int width, out int height)
        {
            width = 0;
            height = 0;

            if (content.Length < 4 || content[0] != 0xFF || content[1] != 0xD8)
            {
                return false;
            }

            var offset = 2;

            for (var segment = 0; segment < MaxJpegSegments; segment++)
            {
                while (offset < content.Length - 1 && content[offset] == 0xFF && content[offset + 1] == 0xFF)
                {
                    offset++;
                }

                if (offset > content.Length - 4 || content[offset] != 0xFF)
                {
                    return false;
                }

                var marker = content[offset + 1];

                switch (marker)
                {
                    case 0x01 or >= 0xD0 and <= 0xD8:
                        offset += 2;
                        continue;
                    case 0xD9 or 0xDA:
                        return false;
                }

                var length = BinaryPrimitives.ReadUInt16BigEndian(content.Slice(offset + 2, 2));

                if (length < 2)
                {
                    return false;
                }

                if (marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC)
                {
                    if (length < 7 || offset > content.Length - 9)
                    {
                        return false;
                    }

                    height = BinaryPrimitives.ReadUInt16BigEndian(content.Slice(offset + 5, 2));
                    width = BinaryPrimitives.ReadUInt16BigEndian(content.Slice(offset + 7, 2));

                    return true;
                }

                offset += 2 + length;
            }

            return false;
        }

        private static bool TryReadWebp(ReadOnlySpan<byte> content, out int width, out int height)
        {
            width = 0;
            height = 0;

            if (content.Length < 30 || !content.StartsWith("RIFF"u8) || !content.Slice(8, 4).SequenceEqual("WEBP"u8))
            {
                return false;
            }

            var chunk = content.Slice(12, 4);

            if (chunk.SequenceEqual("VP8X"u8))
            {
                width = ReadUInt24(content.Slice(24, 3)) + 1;
                height = ReadUInt24(content.Slice(27, 3)) + 1;

                return true;
            }

            if (chunk.SequenceEqual("VP8L"u8))
            {
                if (content[20] != 0x2F)
                {
                    return false;
                }

                var bits = BinaryPrimitives.ReadUInt32LittleEndian(content.Slice(21, 4));
                width = (int)(bits & 0x3FFF) + 1;
                height = (int)((bits >> 14) & 0x3FFF) + 1;

                return true;
            }

            if (!chunk.SequenceEqual("VP8 "u8) || content[23] != 0x9D || content[24] != 0x01 || content[25] != 0x2A)
            {
                return false;
            }

            width = BinaryPrimitives.ReadUInt16LittleEndian(content.Slice(26, 2)) & 0x3FFF;
            height = BinaryPrimitives.ReadUInt16LittleEndian(content.Slice(28, 2)) & 0x3FFF;

            return true;
        }

        private static int ReadUInt24(ReadOnlySpan<byte> value)
        {
            return value[0] | (value[1] << 8) | (value[2] << 16);
        }
    }
}
