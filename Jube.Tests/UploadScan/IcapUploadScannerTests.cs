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
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.UploadScan.Models;
using Jube.UploadScan;
using Jube.UploadScan.Models;
using Xunit;

namespace Jube.Test.UploadScan
{
    [Trait("Category", "Unit")]
    public sealed partial class IcapUploadScannerTests
    {
        [GeneratedRegex(@"req-hdr=0, res-hdr=(\d+), res-body=(\d+)")]
        private static partial Regex ResponseOffsets();

        [GeneratedRegex(@"req-hdr=0, req-body=(\d+)")]
        private static partial Regex RequestOffsets();

        private static async Task<UploadScanVerdict> ScanAsync(FakeIcapServer server, byte[] content,
            string method = "RESPMOD", string? headerName = null, string? headerValue = null)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            using var stream = new MemoryStream(content);

            return await new IcapUploadScanner().ScanAsync(stream, content.Length, ".pdf",
                UploadScanTestSettings.For(server.Port, UploadScanProvider.Icap, method: method,
                    headerName: headerName, headerValue: headerValue), timeout.Token);
        }

        [Fact]
        public async Task NoModificationIsCleanAndTheContentArrivesWholeAsync()
        {
            await using var server = new FakeIcapServer();
            var content = new byte[200_000];
            content[^1] = 9;

            (await ScanAsync(server, content)).Outcome.Should().Be(UploadScanOutcome.Clean);

            server.Content.Should().Equal(content);
            Encoding.ASCII.GetString(server.Received).Should().EndWith("\r\n0\r\n\r\n");
        }

        [Theory]
        [InlineData("X-Virus-ID: Eicar", "Eicar")]
        [InlineData("X-Infection-Found: Type=0; Resolution=2; Threat=Eicar-Threat;", "Eicar-Threat")]
        [InlineData("X-Violations-Found: 1", null)]
        public async Task AnInfectionHeaderIsInfectedWithTheSignatureAsync(string header, string? signature)
        {
            var response = $"ICAP/1.0 200 OK\r\n{header}\r\nEncapsulated: null-body=0\r\n\r\n";
            await using var server = new FakeIcapServer
            {
                Response = response
            };

            var verdict = await ScanAsync(server, [1]);

            verdict.Outcome.Should().Be(UploadScanOutcome.Infected);
            verdict.Signature.Should().Be(signature);
        }

        [Theory]
        [InlineData("ICAP/1.0 200 OK", UploadScanOutcome.Blocked)]
        [InlineData("ICAP/1.0 100 Continue", UploadScanOutcome.ScannerError)]
        [InlineData("ICAP/1.0 400 Bad Request", UploadScanOutcome.ScannerError)]
        [InlineData("ICAP/1.0 500 Server Error", UploadScanOutcome.Unavailable)]
        [InlineData("ICAP/1.0 503 Service Overloaded", UploadScanOutcome.Unavailable)]
        [InlineData("HTTP/1.1 204 No Content", UploadScanOutcome.ScannerError)]
        public async Task OnlyNoModificationIsCleanAsync(string statusLine, UploadScanOutcome expected)
        {
            var response = statusLine + "\r\n\r\n";
            await using var server = new FakeIcapServer { Response = response };

            (await ScanAsync(server, [1])).Outcome.Should().Be(expected);
        }

        [Theory]
        [InlineData("RESPMOD")]
        [InlineData("REQMOD")]
        public async Task TheEncapsulatedOffsetsAreTheRealBytePositionsAndNoNameOrUserIsSentAsync(string method)
        {
            await using var server = new FakeIcapServer();

            await ScanAsync(server, EicarTestFile.Bytes(), method);

            var encapsulated = Encoding.ASCII.GetString(server.Received, server.EncapsulatedStart,
                server.Received.Length - server.EncapsulatedStart);

            server.Head.Should().StartWith($"{method} icap://127.0.0.1:{server.Port}/avscan ICAP/1.0\r\n")
                .And.Contain("Allow: 204\r\n").And.NotContain("X-Client-IP").And.NotContain("X-Authenticated");

            if (method == "RESPMOD")
            {
                var offsets = ResponseOffsets().Match(server.Head);
                encapsulated.Should().StartWith("GET /upload.pdf HTTP/1.1\r\n");
                encapsulated.IndexOf("HTTP/1.1 200 OK", StringComparison.Ordinal).Should()
                    .Be(int.Parse(offsets.Groups[1].Value));
                encapsulated.IndexOf("44\r\n", int.Parse(offsets.Groups[1].Value), StringComparison.Ordinal)
                    .Should().Be(int.Parse(offsets.Groups[2].Value));
            }
            else
            {
                var offsets = RequestOffsets().Match(server.Head);
                encapsulated.Should().StartWith("POST /upload.pdf HTTP/1.1\r\n");
                encapsulated.IndexOf("44\r\n", StringComparison.Ordinal).Should()
                    .Be(int.Parse(offsets.Groups[1].Value));
            }
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("X-Api-Key", "a-key")]
        public async Task TheExtraHeaderIsSentOnlyWhenSetAsync(string? name, string? value)
        {
            await using var server = new FakeIcapServer();

            await ScanAsync(server, [1], headerName: name, headerValue: value);

            if (name is null)
            {
                server.Head.Should().NotContain("X-Api-Key");
            }
            else
            {
                server.Head.Should().Contain("X-Api-Key: a-key\r\n");
            }
        }

        [Fact]
        public async Task ResponseHeadersBeyondTheCapAreNotCleanAsync()
        {
            var response = "ICAP/1.0 204 No Content\r\nX-Padding: " + new string('a', 100_000) + "\r\n\r\n";
            await using var server = new FakeIcapServer
            {
                Response = response
            };

            (await ScanAsync(server, [1])).Outcome.Should().Be(UploadScanOutcome.ScannerError);
        }

        [Fact]
        public async Task TheProbeAsksForTheOptionsOfTheServiceAsync()
        {
            await using var server = new FakeIcapServer();
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));

            var verdict = await new IcapUploadScanner().ProbeAsync(
                UploadScanTestSettings.For(server.Port, UploadScanProvider.Icap), timeout.Token);

            verdict.Outcome.Should().Be(UploadScanOutcome.Clean);
            server.Head.Should().StartWith("OPTIONS icap://").And.Contain("Encapsulated: null-body=0");
        }
    }
}