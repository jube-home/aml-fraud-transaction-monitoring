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
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Jube.Test.UploadScan.Models;
using Jube.UploadScan;
using Jube.UploadScan.Models;
using Xunit;

namespace Jube.Test.UploadScan
{
    [Trait("Category", "Unit")]
    public sealed class ClamAvUploadScannerTests
    {
        private static async Task<UploadScanVerdict> ScanAsync(FakeClamdServer server, byte[] content)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            using var stream = new MemoryStream(content);

            return await new ClamAvUploadScanner().ScanAsync(stream, content.Length, ".bin",
                UploadScanTestSettings.For(server.Port), timeout.Token);
        }

        [Theory]
        [InlineData(0, new[] { 0 })]
        [InlineData(1, new[] { 1, 0 })]
        [InlineData(65536, new[] { 65536, 0 })]
        [InlineData(65537, new[] { 65536, 1, 0 })]
        public async Task TheContentIsSentAsLengthPrefixedChunksWithATerminatorAsync(int size, int[] chunks)
        {
            await using var server = new FakeClamdServer();
            var content = Enumerable.Range(0, size).Select(i => (byte)(i % 251)).ToArray();

            var verdict = await ScanAsync(server, content);

            verdict.Outcome.Should().Be(UploadScanOutcome.Clean);
            server.Command.Should().Be("zINSTREAM\0");
            server.ChunkLengths.Should().Equal(chunks);
            server.Content.Should().Equal(content);
        }

        [Fact]
        public async Task TheTestFileIsReportedInfectedWithItsSignatureAsync()
        {
            await using var server = new FakeClamdServer();

            var verdict = await ScanAsync(server, EicarTestFile.Bytes());

            verdict.Outcome.Should().Be(UploadScanOutcome.Infected);
            verdict.Signature.Should().Be(EicarTestFile.Signature);
        }

        [Theory]
        [InlineData("INSTREAM size limit exceeded. ERROR", UploadScanOutcome.TooLarge)]
        [InlineData("stream: Heuristics.Limits.Exceeded.MaxFileSize FOUND", UploadScanOutcome.TooLarge)]
        [InlineData("stream: Can't allocate memory ERROR", UploadScanOutcome.ScannerError)]
        [InlineData("nonsense", UploadScanOutcome.ScannerError)]
        [InlineData("stream: OK and more", UploadScanOutcome.ScannerError)]
        public async Task AReplyThatIsNotExactlyOkIsNeverCleanAsync(string reply, UploadScanOutcome expected)
        {
            await using var server = new FakeClamdServer { Reply = reply };

            (await ScanAsync(server, [1, 2, 3])).Outcome.Should().Be(expected);
        }

        [Fact]
        public async Task ASizeLimitReachedPartWayThroughTheStreamIsTooLargeAsync()
        {
            await using var server = new FakeClamdServer { StreamLimit = 65536 };

            (await ScanAsync(server, new byte[512 * 1024])).Outcome.Should().Be(UploadScanOutcome.TooLarge);
        }

        [Fact]
        public async Task AServerThatClosesWithoutReplyingIsUnavailableAsync()
        {
            await using var server = new FakeClamdServer { CloseWithoutReply = true };

            (await ScanAsync(server, [1])).Outcome.Should().Be(UploadScanOutcome.Unavailable);
        }

        [Theory]
        [InlineData(null, UploadScanOutcome.Clean)]
        [InlineData("NOPE", UploadScanOutcome.ScannerError)]
        public async Task TheProbeExpectsPongAsync(string? reply, UploadScanOutcome expected)
        {
            await using var server = new FakeClamdServer { Reply = reply };
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));

            var verdict = await new ClamAvUploadScanner()
                .ProbeAsync(UploadScanTestSettings.For(server.Port), timeout.Token);

            verdict.Outcome.Should().Be(expected);
            server.Command.Should().Be("zPING\0");
        }

        [Fact]
        public async Task ARefusedConnectionIsUnavailableThroughTheGateAsync()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            var writer = new RecordingUploadScanEventWriter();
            var gate = new UploadScanGate(() => UploadScanTestSettings.For(port), UploadScanners.For, writer,
                TestLog.NoOp, TestLog.NoOp);

            var refused = await gate.RefusalAsync([1]);

            refused.Should().Be(UploadScanOutcome.Unavailable);
        }

        [Fact]
        public async Task AServerThatNeverRepliesTimesOutWithinTheConfiguredTimeAsync()
        {
            await using var server = new FakeClamdServer { Silent = true };
            var gate = new UploadScanGate(
                // ReSharper disable once AccessToDisposedClosure
                () => UploadScanTestSettings.For(server.Port, timeout: TimeSpan.FromMilliseconds(500)),
                UploadScanners.For, new RecordingUploadScanEventWriter(), TestLog.NoOp, TestLog.NoOp);

            var refused = await gate.RefusalAsync([1]).WaitAsync(TimeSpan.FromMinutes(2));

            refused.Should().Be(UploadScanOutcome.TimedOut);
        }
    }
}