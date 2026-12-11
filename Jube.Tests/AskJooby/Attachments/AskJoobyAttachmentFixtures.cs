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
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Jube.Test.AskJooby.Attachments
{
    internal static class AskJoobyAttachmentFixtures
    {
        public static byte[] Ascii(string text)
        {
            return Encoding.Latin1.GetBytes(text);
        }

        public static byte[] Png(int width, int height)
        {
            var header = new byte[13];
            BinaryPrimitives.WriteInt32BigEndian(header, width);
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
            header[8] = 8;

            var pixels = width is > 0 and <= 64 && height is > 0 and <= 64
                ? new byte[(width + 1) * height]
                : new byte[2];

            using var compressed = new MemoryStream();

            using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, true))
            {
                zlib.Write(pixels);
            }

            return
            [
                0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
                .. Chunk("IHDR", header),
                .. Chunk("IDAT", compressed.ToArray()),
                .. Chunk("IEND", [])
            ];
        }

        public static byte[] Gif(int width, int height)
        {
            return
            [
                .. Ascii("GIF89a"), (byte)width, (byte)(width >> 8), (byte)height, (byte)(height >> 8), 0, 0, 0, 0x3B
            ];
        }

        public static byte[] Jpeg(int width, int height)
        {
            return
            [
                0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x04, 0x00, 0x00,
                0xFF, 0xC0, 0x00, 0x0B, 0x08, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width,
                0x01, 0x01, 0x11, 0x00,
                0xFF, 0xD9
            ];
        }

        public static byte[] Webp(int width, int height)
        {
            var w = width - 1;
            var h = height - 1;

            return
            [
                .. Ascii("RIFF"), 22, 0, 0, 0, .. Ascii("WEBPVP8X"), 10, 0, 0, 0, 0, 0, 0, 0,
                (byte)w, (byte)(w >> 8), (byte)(w >> 16), (byte)h, (byte)(h >> 8), (byte)(h >> 16)
            ];
        }

        public static byte[] Pdf(IReadOnlyList<byte[]> objects, string trailerExtra = "")
        {
            using var output = new MemoryStream();
            var offsets = new List<long>();
            Write(output, "%PDF-1.7\n");

            for (var i = 0; i < objects.Count; i++)
            {
                offsets.Add(output.Position);
                Write(output, $"{i + 1} 0 obj\n");
                output.Write(objects[i]);
                Write(output, "\nendobj\n");
            }

            var xref = output.Position;
            Write(output, $"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");

            foreach (var offset in offsets)
            {
                Write(output, $"{offset:D10} 00000 n \n");
            }

            Write(output,
                $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R {trailerExtra}>>\nstartxref\n{xref}\n%%EOF");

            return output.ToArray();
        }

        public static byte[] Stream(byte[] data, string dictionary = "", string? length = null)
        {
            return
            [
                .. Ascii($"<< /Length {length ?? data.Length.ToString()} {dictionary}>>\nstream\n"),
                .. data,
                .. Ascii("\nendstream")
            ];
        }

        public static byte[] OnePagePdf(byte[] contentStream, string resources = "",
            params byte[][] extraObjects)
        {
            return Pdf(
            [
                Ascii("<< /Type /Catalog /Pages 2 0 R >>"),
                Ascii("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"),
                Ascii("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << " +
                      $"/Font << /F1 5 0 R >> {resources}>> >>"),
                contentStream,
                Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"),
                .. extraObjects
            ]);
        }

        public static byte[] Deflate(byte[] data)
        {
            using var compressed = new MemoryStream();

            using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, true))
            {
                zlib.Write(data);
            }

            return compressed.ToArray();
        }

        private static byte[] Chunk(string type, byte[] data)
        {
            var body = Ascii(type).Concat(data).ToArray();
            var length = new byte[4];
            var crc = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
            BinaryPrimitives.WriteUInt32BigEndian(crc, Crc(body));

            return [.. length, .. body, .. crc];
        }

        private static uint Crc(byte[] data)
        {
            var crc = 0xFFFFFFFFu;

            foreach (var value in data)
            {
                crc ^= value;

                for (var bit = 0; bit < 8; bit++)
                {
                    crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
                }
            }

            return ~crc;
        }

        private static void Write(MemoryStream output, string text)
        {
            output.Write(Ascii(text));
        }
    }
}
