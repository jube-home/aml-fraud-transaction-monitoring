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
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Test.UploadScan.Models
{
    public sealed class FakeClamdServer : IAsyncDisposable
    {
        private readonly FakeScannerListener listener;

        public FakeClamdServer(X509Certificate2? certificate = null, bool requireClientCertificate = false)
        {
            listener = new FakeScannerListener(ServeAsync, certificate, requireClientCertificate);
        }

        public string? Reply { get; init; }

        public bool Silent { get; init; }

        public bool CloseWithoutReply { get; init; }

        public long? StreamLimit { get; init; }

        public int Port => listener.Port;

        public IEnumerable<string> ClientCertificates => listener.ClientCertificates;

        public string Command { get; private set; } = string.Empty;

        public List<int> ChunkLengths { get; } = [];

        public byte[] Content { get; private set; } = [];

        public ValueTask DisposeAsync()
        {
            return listener.DisposeAsync();
        }

        private async Task ServeAsync(Stream stream, CancellationToken token)
        {
            var command = new List<byte>();
            var one = new byte[1];

            while (await stream.ReadAsync(one, token) == 1)
            {
                command.Add(one[0]);

                if (one[0] == 0)
                {
                    break;
                }
            }

            Command = Encoding.ASCII.GetString([.. command]);

            if (Command == "zINSTREAM\0" && !await ReadContentAsync(stream, token))
            {
                return;
            }

            if (Silent)
            {
                await Task.Delay(Timeout.Infinite, token);
            }

            if (CloseWithoutReply)
            {
                return;
            }

            var reply = Reply ?? (Command == "zPING\0" ? "PONG" : Verdict());

            await stream.WriteAsync(Encoding.ASCII.GetBytes(reply + "\0"), token);
        }

        private async Task<bool> ReadContentAsync(Stream stream, CancellationToken token)
        {
            using var content = new MemoryStream();
            var prefix = new byte[4];

            while (true)
            {
                await stream.ReadExactlyAsync(prefix, token);
                var length = BinaryPrimitives.ReadInt32BigEndian(prefix);
                ChunkLengths.Add(length);

                if (length == 0)
                {
                    break;
                }

                var chunk = new byte[length];
                await stream.ReadExactlyAsync(chunk, token);
                content.Write(chunk);

                if (StreamLimit is not { } limit || content.Length <= limit)
                {
                    continue;
                }

                await stream.WriteAsync("INSTREAM size limit exceeded. ERROR\0"u8.ToArray(), token);

                return false;
            }

            Content = content.ToArray();

            return true;
        }

        private string Verdict()
        {
            return Content.Take(EicarTestFile.Bytes().Length).SequenceEqual(EicarTestFile.Bytes())
                ? $"stream: {EicarTestFile.Signature} FOUND"
                : "stream: OK";
        }
    }
}