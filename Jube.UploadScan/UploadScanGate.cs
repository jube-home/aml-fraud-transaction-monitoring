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

using System.Diagnostics;
using System.Security.Cryptography;
using Jube.UploadScan.Exceptions;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;
using log4net;

namespace Jube.UploadScan
{
    public sealed class UploadScanGate : IUploadScanGate
    {
        private readonly Lock slotsGate = new();
        private readonly ILog log;
        private readonly UploadScanRecorder recorder;
        private readonly Func<UploadScanProvider, IUploadScanner> scanners;
        private readonly Func<UploadScanSettings> settingsSource;
        private SemaphoreSlim? slots;
        private int slotCount;

        public UploadScanGate(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
            : this(new UploadScanSettingsReader(dynamicEnvironment).Read, UploadScanners.For,
                new UploadScanEventWriter(() => dynamicEnvironment.AppSettings("ConnectionString"), log), log,
                LogManager.GetLogger(typeof(UploadScanGate).Assembly, "Jube.Audit"))
        {
        }

        public UploadScanGate(Func<UploadScanSettings> settingsSource,
            Func<UploadScanProvider, IUploadScanner> scanners, IUploadScanEventWriter writer, ILog log, ILog auditLog)
        {
            this.settingsSource = settingsSource;
            this.scanners = scanners;
            this.log = log;
            recorder = new UploadScanRecorder(writer, log, auditLog);
        }

        public bool Enabled => settingsSource().Enabled;

        public async Task EnsureCleanAsync(UploadScanSubject subject, Stream content, long length,
            CancellationToken token)
        {
            var settings = settingsSource();

            if (!settings.Enabled)
            {
                return;
            }

            if (!content.CanSeek)
            {
                throw new ArgumentException("The content to scan must be seekable.", nameof(content));
            }

            token.ThrowIfCancellationRequested();

            var start = content.Position;
            var watch = Stopwatch.StartNew();
            UploadScanVerdict verdict;

            try
            {
                verdict = await ScanAsync(subject, content, length, settings, token).ConfigureAwait(false);
            }
            finally
            {
                content.Position = start;
            }

            UploadScanDiagnostics.Record(subject.Source, verdict.Outcome, settings.Provider,
                watch.Elapsed.TotalMilliseconds);

            if (verdict.Outcome == UploadScanOutcome.Clean)
            {
                return;
            }

            var elapsed = watch.Elapsed;
            var sha256 = verdict.Outcome == UploadScanOutcome.TooLarge && length > settings.MaxBytes
                ? null
                : await HashAsync(content, start, token).ConfigureAwait(false);

            await recorder.RecordAsync(subject, verdict, settings.Provider, length, sha256, elapsed)
                .ConfigureAwait(false);

            throw new UploadScanRefusedException(verdict.Outcome);
        }

        private async Task<UploadScanVerdict> ScanAsync(UploadScanSubject subject, Stream content, long length,
            UploadScanSettings settings, CancellationToken token)
        {
            if (settings.InvalidReason is not null)
            {
                log.Warn($"UploadScan: scanning is on and cannot run, so the upload is refused: " +
                         $"{settings.InvalidReason}.");

                return new UploadScanVerdict(UploadScanOutcome.Unavailable);
            }

            if (length > settings.MaxBytes)
            {
                return new UploadScanVerdict(UploadScanOutcome.TooLarge);
            }

            using var timed = CancellationTokenSource.CreateLinkedTokenSource(token);
            timed.CancelAfter(settings.Timeout);

            var bounded = new UploadScanBoundedStream(content, length);
            SemaphoreSlim? held = null;

            try
            {
                var queue = Slots(settings.MaxConcurrent);
                await queue.WaitAsync(timed.Token).ConfigureAwait(false);
                held = queue;

                var verdict = await scanners(settings.Provider)
                    .ScanAsync(bounded, length, subject.Extension, settings, timed.Token).ConfigureAwait(false);

                if (bounded.Overflowed)
                {
                    return new UploadScanVerdict(UploadScanOutcome.TooLarge);
                }

                return verdict.Outcome == UploadScanOutcome.Clean && bounded.Count != length
                    ? new UploadScanVerdict(UploadScanOutcome.ScannerError)
                    : verdict;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                token.ThrowIfCancellationRequested();

                if (bounded.Overflowed)
                {
                    return new UploadScanVerdict(UploadScanOutcome.TooLarge);
                }

                if (timed.IsCancellationRequested)
                {
                    log.Warn("UploadScan: the scan did not finish in time.");

                    return new UploadScanVerdict(UploadScanOutcome.TimedOut);
                }

                log.Warn($"UploadScan: the scanner could not be used: {ex.GetType().Name}: {ex.Message}");

                return new UploadScanVerdict(UploadScanOutcome.Unavailable);
            }
            finally
            {
                held?.Release();
            }
        }

        private SemaphoreSlim Slots(int wanted)
        {
            lock (slotsGate)
            {
                if (slots is not null && slotCount == wanted)
                {
                    return slots;
                }

                slots = new SemaphoreSlim(wanted, wanted);
                slotCount = wanted;

                return slots;
            }
        }

        private static async Task<string> HashAsync(Stream content, long start, CancellationToken token)
        {
            try
            {
                return Convert.ToHexStringLower(await SHA256.HashDataAsync(content, token).ConfigureAwait(false));
            }
            finally
            {
                content.Position = start;
            }
        }
    }
}