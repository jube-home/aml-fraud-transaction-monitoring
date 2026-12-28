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

using Jube.Resources;
using Jube.Service.UploadScan.Models;
using Jube.UploadScan;
using Jube.UploadScan.Exceptions;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.UploadScan
{
    public sealed class UploadScanGuard(IUploadScanGate gate, IStringLocalizer strings, ILog log)
    {
        public static UploadScanGuard Create(IStringLocalizerFactory stringLocalizerFactory, ILog log,
            IUploadScanGate? gate = null)
        {
            return new UploadScanGuard(gate ?? UploadScanGateProvider.Current,
                stringLocalizerFactory.Create(typeof(UploadScanResources)), log);
        }

        public async Task<UploadScanRefusal?> InspectAsync(UploadScanSubject subject, ReadOnlyMemory<byte> content,
            CancellationToken token)
        {
            try
            {
                await gate.EnsureCleanAsync(subject, content, token).ConfigureAwait(false);

                return null;
            }
            catch (UploadScanRefusedException ex)
            {
                return Refusal(ex.Outcome);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"UploadScan: the upload scan failed source={subject.Source}", ex);

                return Refusal(UploadScanOutcome.Unavailable);
            }
        }

        public async Task<(Stream Content, UploadScanRefusal? Refusal)> InspectStreamAsync(UploadScanSubject subject,
            Stream content, CancellationToken token)
        {
            try
            {
                if (!gate.Enabled)
                {
                    return (content, null);
                }

                if (!content.CanSeek)
                {
                    // codeql[cs/local-not-disposed]
                    var buffer = new MemoryStream();
                    await content.CopyToAsync(buffer, token).ConfigureAwait(false);
                    buffer.Position = 0;
                    content = buffer;
                }

                await gate.EnsureCleanAsync(subject, content, content.Length - content.Position, token)
                    .ConfigureAwait(false);

                return (content, null);
            }
            catch (UploadScanRefusedException ex)
            {
                return (content, Refusal(ex.Outcome));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"UploadScan: the upload scan failed source={subject.Source}", ex);

                return (content, Refusal(UploadScanOutcome.Unavailable));
            }
        }

        private UploadScanRefusal Refusal(UploadScanOutcome outcome)
        {
            return outcome switch
            {
                UploadScanOutcome.Infected or UploadScanOutcome.Blocked => new UploadScanRefusal(
                    "FileRejectedByScanner", strings[UploadScanResources.Rejected], outcome),
                UploadScanOutcome.TooLarge => new UploadScanRefusal("FileTooLargeToScan",
                    strings[UploadScanResources.TooLarge], outcome),
                _ => new UploadScanRefusal("FileScanUnavailable", strings[UploadScanResources.Unavailable], outcome)
            };
        }
    }
}