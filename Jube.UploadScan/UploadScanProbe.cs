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
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;
using log4net;

namespace Jube.UploadScan
{
    public sealed class UploadScanProbe(
        Func<UploadScanSettings> settingsSource,
        Func<UploadScanProvider, IUploadScanner> scanners,
        IUploadScanEventWriter writer,
        ILog log,
        ILog auditLog)
    {
        private readonly UploadScanRecorder recorder = new(writer, log, auditLog);

        public async Task<UploadScanOutcome?> RunAsync(CancellationToken token)
        {
            var settings = settingsSource();

            if (!settings.Enabled)
            {
                return null;
            }

            var watch = Stopwatch.StartNew();
            var verdict = await ProbeAsync(settings, token).ConfigureAwait(false);

            if (verdict.Outcome != UploadScanOutcome.Clean)
            {
                await recorder.RecordAsync(new UploadScanSubject(UploadScanSource.Probe), verdict, settings.Provider,
                    null, null, watch.Elapsed).ConfigureAwait(false);
            }

            return verdict.Outcome;
        }

        private async Task<UploadScanVerdict> ProbeAsync(UploadScanSettings settings, CancellationToken token)
        {
            if (settings.InvalidReason is not null)
            {
                log.Warn($"UploadScan: scanning is on and cannot run: {settings.InvalidReason}.");

                return new UploadScanVerdict(UploadScanOutcome.Unavailable);
            }

            using var timed = CancellationTokenSource.CreateLinkedTokenSource(token);
            timed.CancelAfter(settings.Timeout);

            try
            {
                return await scanners(settings.Provider).ProbeAsync(settings, timed.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                token.ThrowIfCancellationRequested();

                log.Warn($"UploadScan: the scanner did not answer the probe: {ex.GetType().Name}: {ex.Message}");

                return new UploadScanVerdict(timed.IsCancellationRequested
                    ? UploadScanOutcome.TimedOut
                    : UploadScanOutcome.Unavailable);
            }
        }
    }
}