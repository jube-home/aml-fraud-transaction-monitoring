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
using System.Text;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;

namespace Jube.UploadScan
{
    public sealed class ClamAvUploadScanner : IUploadScanner
    {
        private const int ChunkBytes = 65536;
        private const int MaximumReplyBytes = 4096;
        private const string ReplyPrefix = "stream: ";
        private const string FoundSuffix = " FOUND";
        private const string LimitSignature = "Heuristics.Limits.Exceeded";

        public async Task<UploadScanVerdict> ScanAsync(Stream content, long length, string? extension,
            UploadScanSettings settings, CancellationToken token)
        {
            await using var stream = await UploadScanTransport.OpenAsync(settings, token).ConfigureAwait(false);

            var sent = true;

            try
            {
                await SendAsync(stream, content, token).ConfigureAwait(false);
            }
            catch (IOException)
            {
                sent = false;
            }

            var (reply, terminated) = await ReadReplyAsync(stream, token).ConfigureAwait(false);

            return Verdict(reply, sent && terminated);
        }

        public async Task<UploadScanVerdict> ProbeAsync(UploadScanSettings settings, CancellationToken token)
        {
            await using var stream = await UploadScanTransport.OpenAsync(settings, token).ConfigureAwait(false);

            await stream.WriteAsync("zPING\0"u8.ToArray(), token).ConfigureAwait(false);
            await stream.FlushAsync(token).ConfigureAwait(false);

            var (reply, _) = await ReadReplyAsync(stream, token).ConfigureAwait(false);

            return reply.Length == 0
                ? new UploadScanVerdict(UploadScanOutcome.Unavailable)
                : new UploadScanVerdict(reply == "PONG" ? UploadScanOutcome.Clean : UploadScanOutcome.ScannerError);
        }

        private static async Task SendAsync(Stream stream, Stream content, CancellationToken token)
        {
            await stream.WriteAsync("zINSTREAM\0"u8.ToArray(), token).ConfigureAwait(false);

            var buffer = new byte[ChunkBytes + sizeof(int)];

            while (true)
            {
                var read = await content.ReadAtLeastAsync(buffer.AsMemory(sizeof(int)), ChunkBytes, false, token)
                    .ConfigureAwait(false);

                BinaryPrimitives.WriteInt32BigEndian(buffer, read);

                await stream.WriteAsync(buffer.AsMemory(0, sizeof(int) + read), token).ConfigureAwait(false);

                if (read == 0)
                {
                    break;
                }
            }

            await stream.FlushAsync(token).ConfigureAwait(false);
        }

        private static async Task<(string Reply, bool Terminated)> ReadReplyAsync(Stream stream,
            CancellationToken token)
        {
            var buffer = new byte[MaximumReplyBytes];
            var held = 0;

            try
            {
                while (held < buffer.Length)
                {
                    var read = await stream.ReadAsync(buffer.AsMemory(held), token).ConfigureAwait(false);

                    if (read == 0)
                    {
                        break;
                    }

                    var terminator = Array.IndexOf(buffer, (byte)0, held, read);
                    held += read;

                    if (terminator >= 0)
                    {
                        return (Encoding.UTF8.GetString(buffer, 0, terminator), true);
                    }
                }
            }
            catch (IOException)
            {
                return (Encoding.UTF8.GetString(buffer, 0, held), false);
            }

            return (Encoding.UTF8.GetString(buffer, 0, held), false);
        }

        private static UploadScanVerdict Verdict(string reply, bool complete)
        {
            if (reply.Length == 0)
            {
                return new UploadScanVerdict(UploadScanOutcome.Unavailable);
            }

            if (reply.Contains("size limit exceeded", StringComparison.OrdinalIgnoreCase))
            {
                return new UploadScanVerdict(UploadScanOutcome.TooLarge);
            }

            if (reply.StartsWith(ReplyPrefix, StringComparison.Ordinal)
                && reply.EndsWith(FoundSuffix, StringComparison.Ordinal)
                && reply.Length > ReplyPrefix.Length + FoundSuffix.Length)
            {
                var signature = reply[ReplyPrefix.Length..^FoundSuffix.Length];

                return signature.StartsWith(LimitSignature, StringComparison.Ordinal)
                    ? new UploadScanVerdict(UploadScanOutcome.TooLarge, signature)
                    : new UploadScanVerdict(UploadScanOutcome.Infected, signature);
            }

            if (!complete)
            {
                return new UploadScanVerdict(UploadScanOutcome.Unavailable);
            }

            return new UploadScanVerdict(reply == ReplyPrefix + "OK"
                ? UploadScanOutcome.Clean
                : UploadScanOutcome.ScannerError);
        }
    }
}
