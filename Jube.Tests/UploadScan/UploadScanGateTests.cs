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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Jube.Test.UploadScan.Models;
using Jube.UploadScan;
using Jube.UploadScan.Exceptions;
using Jube.UploadScan.Models;
using Xunit;

namespace Jube.Test.UploadScan
{
    [Trait("Category", "Unit")]
    public sealed class UploadScanGateTests
    {
        private readonly TestLog audit = new();
        private readonly TestLog log = new();
        private readonly RecordingUploadScanEventWriter writer = new();

        private static UploadScanSubject Subject()
        {
            return new UploadScanSubject(UploadScanSource.CaseFile, 7, "someone", "file.bin");
        }

        private UploadScanGate Gate(StubUploadScanner scanner, UploadScanSettings? settings = null,
            RecordingUploadScanEventWriter? events = null)
        {
            var held = settings ?? UploadScanTestSettings.For(1);

            return new UploadScanGate(() => held, _ => scanner, events ?? writer, log, audit);
        }

        private static StubUploadScanner Answering(UploadScanOutcome outcome, string? signature = null)
        {
            return new StubUploadScanner(_ => Task.FromResult(new UploadScanVerdict(outcome, signature)));
        }

        [Fact]
        public async Task WhenOffNeitherTheStreamNorTheScannerIsTouchedAsync()
        {
            var scanner = new StubUploadScanner();

            await Gate(scanner, UploadScanSettings.Off)
                .EnsureCleanAsync(Subject(), new UntouchableStream(), long.MaxValue, CancellationToken.None);

            scanner.Calls.Should().Be(0);
            writer.Events.Should().BeEmpty();
            audit.Entries.Should().BeEmpty();
            log.Entries.Should().BeEmpty();
        }

        [Fact]
        public async Task ContentOverTheLimitIsRefusedWithoutAConnectionAsync()
        {
            var scanner = new StubUploadScanner();
            var gate = Gate(scanner, UploadScanTestSettings.For(1, maxBytes: 2));

            (await gate.RefusalAsync([1, 2, 3])).Should().Be(UploadScanOutcome.TooLarge);

            scanner.Calls.Should().Be(0);
            writer.Events.Should().ContainSingle().Which.ContentSha256.Should().BeNull();
        }

        [Fact]
        public async Task AStreamLongerThanDeclaredIsRefusedAsync()
        {
            using var content = new MemoryStream(new byte[10]);

            var refused = await Assert.ThrowsAsync<UploadScanRefusedException>(() =>
                Gate(new StubUploadScanner()).EnsureCleanAsync(Subject(), content, 5, CancellationToken.None));

            refused.Outcome.Should().Be(UploadScanOutcome.TooLarge);
            content.Position.Should().Be(0);
        }

        [Theory]
        [InlineData(UploadScanOutcome.Infected)]
        [InlineData(UploadScanOutcome.Blocked)]
        [InlineData(UploadScanOutcome.Unavailable)]
        [InlineData(UploadScanOutcome.TimedOut)]
        [InlineData(UploadScanOutcome.TooLarge)]
        [InlineData(UploadScanOutcome.ScannerError)]
        public async Task EveryOutcomeThatIsNotCleanThrowsAndWritesOneEventAsync(UploadScanOutcome outcome)
        {
            (await Gate(Answering(outcome)).RefusalAsync([1, 2, 3])).Should().Be(outcome);

            var recorded = writer.Events.Should().ContainSingle().Subject;
            recorded.OutcomeId.Should().Be((short)outcome);
            recorded.SourceId.Should().Be((short)UploadScanSource.CaseFile);
            recorded.TenantRegistryId.Should().Be(7);
            recorded.CreatedUser.Should().Be("someone");
            recorded.SizeBytes.Should().Be(3);
            recorded.Extension.Should().Be(".bin");
            recorded.ContentSha256.Should()
                .Be("039058c6f2c0cb492c533b0a4d14ef77cc0f78abccced5287d84a1a2011cfb81");
        }

        [Fact]
        public async Task CleanWritesNothingAndLeavesTheStreamWhereItWasAsync()
        {
            using var content = new MemoryStream(new byte[10]);
            content.Position = 4;

            await Gate(new StubUploadScanner()).EnsureCleanAsync(Subject(), content, 6, CancellationToken.None);

            content.Position.Should().Be(4);
            writer.Events.Should().BeEmpty();
        }

        [Fact]
        public async Task AScannerThatThrowsOrSettingsThatAreInvalidRefuseAsUnavailableAsync()
        {
            var throwing = new StubUploadScanner(_ => throw new IOException("gone"));
            var invalid = new UploadScanSettings { Enabled = true, InvalidReason = "no host" };

            (await Gate(throwing).RefusalAsync([1])).Should().Be(UploadScanOutcome.Unavailable);
            (await Gate(new StubUploadScanner(), invalid).RefusalAsync([1])).Should()
                .Be(UploadScanOutcome.Unavailable);
        }

        [Fact]
        public async Task ARecordThatCannotBeWrittenStillRefusesAsync()
        {
            var gate = Gate(Answering(UploadScanOutcome.Infected), events: new RecordingUploadScanEventWriter(true));

            (await gate.RefusalAsync([1])).Should().Be(UploadScanOutcome.Infected);

            log.Entries.Should().Contain(e => e.Level == "ERROR");
        }

        [Fact]
        public async Task CancellationByTheCallerIsNotARefusalAsync()
        {
            using var cancel = new CancellationTokenSource();
            var scanner = new StubUploadScanner(async token =>
            {
                // ReSharper disable once AccessToDisposedClosure
                await cancel.CancelAsync();
                token.ThrowIfCancellationRequested();

                return new UploadScanVerdict(UploadScanOutcome.Clean);
            });

            // ReSharper disable once AccessToDisposedClosure
            await FluentActions.Awaiting(() => Gate(scanner).RefusalAsync([1], token: cancel.Token))
                .Should().ThrowAsync<OperationCanceledException>();

            writer.Events.Should().BeEmpty();
        }

        [Fact]
        public async Task TheConcurrencyLimitHoldsAndWaitingCountsAgainstTheTimeoutAsync()
        {
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var scanner = new StubUploadScanner(async _ =>
            {
#pragma warning disable VSTHRD003
                await release.Task;
#pragma warning restore VSTHRD003

                return new UploadScanVerdict(UploadScanOutcome.Clean);
            });
            var gate = Gate(scanner,
                UploadScanTestSettings.For(1, maxConcurrent: 1, timeout: TimeSpan.FromMilliseconds(500)));

            var first = gate.RefusalAsync([1]);
            for (var i = 0; i < 3000 && scanner.Calls == 0; i++)
            {
                await Task.Delay(10);
            }

            var second = await gate.RefusalAsync([1]).WaitAsync(TimeSpan.FromMinutes(2));

            second.Should().Be(UploadScanOutcome.TimedOut);
            scanner.Calls.Should().Be(1);
            release.SetResult();
            (await first).Should().Be(UploadScanOutcome.Clean);
        }

        [Fact]
        public async Task NeitherTheAuditLineNorTheEventCarriesTheFileNameAsync()
        {
            const string name = "very-distinctive-statement.pdf";

            await Gate(Answering(UploadScanOutcome.Infected, "Threat\r\nforged")).RefusalAsync([1], name);

            var line = audit.Entries.Should().ContainSingle().Subject.Message;
            line.Should().StartWith("area=UploadScan op=Refuse source=1 outcome=2 provider=1 tenant=7 actor=someone")
                .And.Contain("signature=Threatforged").And.NotContain("very-distinctive");
            log.Entries.Should().NotContain(e => e.Message.Contains("very-distinctive"));

            var recorded = writer.Events.Single();
            string?[] texts = [recorded.CreatedUser, recorded.Extension, recorded.SignatureName, recorded.Instance];
            texts.Should().NotContain(t => t != null && t.Contains("very-distinctive"));
        }

        [Fact]
        public async Task TheExtraHeaderValueIsNeverLoggedOrRecordedAsync()
        {
            var settings = UploadScanTestSettings.For(1, UploadScanProvider.Icap, headerName: "X-Api-Key",
                headerValue: "very-secret-value");
            var throwing = new StubUploadScanner(_ => throw new IOException("gone"));

            await Gate(throwing, settings).RefusalAsync([1]);

            audit.Entries.Concat(log.Entries).Should().NotContain(e => e.Message.Contains("very-secret-value"));
        }

        [Fact]
        public async Task TheProbeRecordsOnlyAFailureAndDoesNothingWhenOffAsync()
        {
            var off = new StubUploadScanner();
            var down = Answering(UploadScanOutcome.Unavailable);

            (await Probe(off, UploadScanSettings.Off).RunAsync(CancellationToken.None)).Should().BeNull();
            off.Calls.Should().Be(0);
            (await Probe(new StubUploadScanner(), UploadScanTestSettings.For(1)).RunAsync(CancellationToken.None))
                .Should().Be(UploadScanOutcome.Clean);
            writer.Events.Should().BeEmpty();

            await Probe(down, UploadScanTestSettings.For(1)).RunAsync(CancellationToken.None);

            var recorded = writer.Events.Should().ContainSingle().Subject;
            recorded.SourceId.Should().Be((short)UploadScanSource.Probe);
            recorded.OutcomeId.Should().Be((short)UploadScanOutcome.Unavailable);
            recorded.SizeBytes.Should().BeNull();

            return;

            UploadScanProbe Probe(StubUploadScanner scanner, UploadScanSettings settings) =>
                new(() => settings, _ => scanner, writer, log, audit);
        }
    }
}