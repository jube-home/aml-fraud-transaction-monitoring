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

using System.Globalization;
using System.Text;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;

namespace Jube.UploadScan
{
    public sealed class IcapUploadScanner : IUploadScanner
    {
        private const int ChunkBytes = 65536;
        private const int MaximumHeaderBytes = 16384;

        public async Task<UploadScanVerdict> ScanAsync(Stream content, long length, string? extension,
            UploadScanSettings settings, CancellationToken token)
        {
            await using var stream = await UploadScanTransport.OpenAsync(settings, token).ConfigureAwait(false);

            var sent = true;

            try
            {
                await stream.WriteAsync(ScanRequest(length, extension, settings), token).ConfigureAwait(false);
                await SendBodyAsync(stream, content, token).ConfigureAwait(false);
            }
            catch (IOException)
            {
                sent = false;
            }

            var response = await ReadResponseAsync(stream, token).ConfigureAwait(false);

            return Verdict(response.Status, response.Headers, response.Received, sent);
        }

        public async Task<UploadScanVerdict> ProbeAsync(UploadScanSettings settings, CancellationToken token)
        {
            await using var stream = await UploadScanTransport.OpenAsync(settings, token).ConfigureAwait(false);

            var request = new StringBuilder();
            AppendRequestHead(request, "OPTIONS", settings);
            request.Append("Encapsulated: null-body=0\r\n\r\n");

            await stream.WriteAsync(Encoding.UTF8.GetBytes(request.ToString()), token).ConfigureAwait(false);
            await stream.FlushAsync(token).ConfigureAwait(false);

            var response = await ReadResponseAsync(stream, token).ConfigureAwait(false);

            if (response.Received == 0)
            {
                return new UploadScanVerdict(UploadScanOutcome.Unavailable);
            }

            return new UploadScanVerdict(response.Status switch
            {
                200 => UploadScanOutcome.Clean,
                >= 500 => UploadScanOutcome.Unavailable,
                _ => UploadScanOutcome.ScannerError
            });
        }

        public static byte[] ScanRequest(long length, string? extension, UploadScanSettings settings)
        {
            var reqmod = settings.IcapMethod == "REQMOD";
            var target = "/upload" + extension;
            var contentLength = length.ToString(CultureInfo.InvariantCulture);

            var requestHeader = reqmod
                ? $"POST {target} HTTP/1.1\r\nHost: upload.invalid\r\n" +
                  $"Content-Type: application/octet-stream\r\nContent-Length: {contentLength}\r\n\r\n"
                : $"GET {target} HTTP/1.1\r\nHost: upload.invalid\r\n\r\n";

            var responseHeader = reqmod
                ? string.Empty
                : "HTTP/1.1 200 OK\r\nContent-Type: application/octet-stream\r\n" +
                  $"Content-Length: {contentLength}\r\n\r\n";

            var requestBytes = Encoding.UTF8.GetByteCount(requestHeader);
            var responseBytes = Encoding.UTF8.GetByteCount(responseHeader);

            var message = new StringBuilder();
            AppendRequestHead(message, settings.IcapMethod, settings);
            message.Append("Allow: 204\r\n");

            message.Append(reqmod
                ? string.Create(CultureInfo.InvariantCulture,
                    $"Encapsulated: req-hdr=0, req-body={requestBytes}\r\n\r\n")
                : string.Create(CultureInfo.InvariantCulture,
                    $"Encapsulated: req-hdr=0, res-hdr={requestBytes}, res-body={requestBytes + responseBytes}\r\n\r\n"));

            message.Append(requestHeader).Append(responseHeader);

            return Encoding.UTF8.GetBytes(message.ToString());
        }

        private static void AppendRequestHead(StringBuilder message, string method, UploadScanSettings settings)
        {
            var host = settings.Host.Contains(':') ? $"[{settings.Host}]" : settings.Host;

            message.Append(CultureInfo.InvariantCulture,
                $"{method} icap://{host}:{settings.Port}/{settings.IcapService} ICAP/1.0\r\n");
            message.Append(CultureInfo.InvariantCulture, $"Host: {host}\r\n");
            message.Append("Connection: close\r\n");

            if (settings.IcapHeaderName is not null && settings.IcapHeaderValue is not null)
            {
                message.Append(CultureInfo.InvariantCulture,
                    $"{settings.IcapHeaderName}: {settings.IcapHeaderValue}\r\n");
            }
        }

        private static async Task SendBodyAsync(Stream stream, Stream content, CancellationToken token)
        {
            var buffer = new byte[ChunkBytes];

            while (true)
            {
                var read = await content.ReadAtLeastAsync(buffer, ChunkBytes, false, token).ConfigureAwait(false);

                if (read == 0)
                {
                    break;
                }

                var size = Encoding.ASCII.GetBytes(read.ToString("x", CultureInfo.InvariantCulture) + "\r\n");

                await stream.WriteAsync(size, token).ConfigureAwait(false);
                await stream.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
                await stream.WriteAsync("\r\n"u8.ToArray(), token).ConfigureAwait(false);
            }

            await stream.WriteAsync("0\r\n\r\n"u8.ToArray(), token).ConfigureAwait(false);
            await stream.FlushAsync(token).ConfigureAwait(false);
        }

        private static async Task<(int Status, Dictionary<string, string> Headers, int Received)> ReadResponseAsync(
            Stream stream, CancellationToken token)
        {
            var buffer = new byte[MaximumHeaderBytes];
            var held = 0;
            var end = -1;
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                while (held < buffer.Length && end < 0)
                {
                    var read = await stream.ReadAsync(buffer.AsMemory(held), token).ConfigureAwait(false);

                    if (read == 0)
                    {
                        break;
                    }

                    held += read;
                    end = buffer.AsSpan(0, held).IndexOf("\r\n\r\n"u8);
                }
            }
            catch (IOException)
            {
                end = buffer.AsSpan(0, held).IndexOf("\r\n\r\n"u8);
            }

            if (end < 0)
            {
                return (0, headers, held);
            }

            var lines = Encoding.UTF8.GetString(buffer, 0, end).Split("\r\n");
            var status = lines[0].Split(' ', 3);

            foreach (var line in lines.Skip(1))
            {
                var colon = line.IndexOf(':');

                if (colon > 0)
                {
                    headers[line[..colon].Trim()] = line[(colon + 1)..].Trim();
                }
            }

            return status.Length > 1 && status[0].StartsWith("ICAP/", StringComparison.Ordinal)
                                     && int.TryParse(status[1], NumberStyles.None, CultureInfo.InvariantCulture,
                                         out var code)
                ? (code, headers, held)
                : (0, headers, held);
        }

        private static UploadScanVerdict Verdict(int status, Dictionary<string, string> headers, int received,
            bool sent)
        {
            if (received == 0)
            {
                return new UploadScanVerdict(UploadScanOutcome.Unavailable);
            }

            return status switch
            {
                200 => Found(headers),
                >= 500 => new UploadScanVerdict(UploadScanOutcome.Unavailable),
                not 204 => new UploadScanVerdict(UploadScanOutcome.ScannerError),
                _ => new UploadScanVerdict(sent ? UploadScanOutcome.Clean : UploadScanOutcome.Unavailable)
            };
        }

        private static UploadScanVerdict Found(Dictionary<string, string> headers)
        {
            var named = headers.TryGetValue("X-Virus-ID", out var virus);
            var found = headers.TryGetValue("X-Infection-Found", out var infection);

            if (!named && !found && !headers.ContainsKey("X-Violations-Found"))
            {
                return new UploadScanVerdict(UploadScanOutcome.Blocked);
            }

            var threat = infection?.Split(';', StringSplitOptions.TrimEntries)
                .FirstOrDefault(part => part.StartsWith("Threat=", StringComparison.OrdinalIgnoreCase));

            return new UploadScanVerdict(UploadScanOutcome.Infected, virus ?? threat?["Threat=".Length..]);
        }
    }
}
