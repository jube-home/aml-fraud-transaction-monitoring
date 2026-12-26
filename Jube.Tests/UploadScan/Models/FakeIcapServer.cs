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
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Test.UploadScan.Models
{
    public sealed class FakeIcapServer : IAsyncDisposable
    {
        private readonly FakeScannerListener listener;

        public FakeIcapServer(X509Certificate2? certificate = null)
        {
            listener = new FakeScannerListener(ServeAsync, certificate);
        }

        public string? Response { get; init; }

        public int Port => listener.Port;

        public byte[] Received { get; private set; } = [];

        public byte[] Content { get; private set; } = [];

        public string Head { get; private set; } = string.Empty;

        public int EncapsulatedStart { get; private set; }

        public ValueTask DisposeAsync()
        {
            return listener.DisposeAsync();
        }

        private async Task ServeAsync(Stream stream, CancellationToken token)
        {
            using var received = new MemoryStream();
            var head = await ReadUntilAsync(stream, received, "\r\n\r\n", token);
            Head = head;
            EncapsulatedStart = (int)received.Length;

            if (!head.StartsWith("OPTIONS ", StringComparison.Ordinal))
            {
                var offsets = Regex.Match(head, "Encapsulated: (.*)\r\n").Groups[1].Value;
                var body = int.Parse(offsets.Split('=').Last(), CultureInfo.InvariantCulture);

                await ReadAsync(stream, received, body, token);

                using var content = new MemoryStream();

                while (true)
                {
                    var size = int.Parse((await ReadUntilAsync(stream, received, "\r\n", token)).Trim(),
                        NumberStyles.HexNumber, CultureInfo.InvariantCulture);

                    if (size == 0)
                    {
                        await ReadAsync(stream, received, 2, token);

                        break;
                    }

                    content.Write(await ReadAsync(stream, received, size, token));
                    await ReadAsync(stream, received, 2, token);
                }

                Content = content.ToArray();
            }

            Received = received.ToArray();

            await stream.WriteAsync(Encoding.ASCII.GetBytes(Response ?? Verdict()), token);
        }

        private static async Task<byte[]> ReadAsync(Stream stream, MemoryStream received, int count,
            CancellationToken token)
        {
            var bytes = new byte[count];
            await stream.ReadExactlyAsync(bytes, token);
            received.Write(bytes);

            return bytes;
        }

        private static async Task<string> ReadUntilAsync(Stream stream, MemoryStream received, string terminator,
            CancellationToken token)
        {
            var read = new List<byte>();
            var end = Encoding.ASCII.GetBytes(terminator);

            while (read.Count < end.Length || !read.Skip(read.Count - end.Length).SequenceEqual(end))
            {
                read.Add((await ReadAsync(stream, received, 1, token))[0]);
            }

            return Encoding.ASCII.GetString([.. read]);
        }

        private string Verdict()
        {
            if (Head.StartsWith("OPTIONS ", StringComparison.Ordinal))
            {
                return "ICAP/1.0 200 OK\r\nISTag: \"fake\"\r\nEncapsulated: null-body=0\r\n\r\n";
            }

            return Content.Take(EicarTestFile.Bytes().Length).SequenceEqual(EicarTestFile.Bytes())
                ? $"ICAP/1.0 200 OK\r\nISTag: \"fake\"\r\nX-Virus-ID: {EicarTestFile.Signature}\r\n" +
                  "Encapsulated: res-hdr=0, null-body=0\r\n\r\n"
                : "ICAP/1.0 204 No Content\r\nISTag: \"fake\"\r\n\r\n";
        }
    }
}