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

using System.Net;
using Jube.Data.Poco;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;
using log4net;

namespace Jube.UploadScan
{
    public sealed class UploadScanRecorder(IUploadScanEventWriter writer, ILog log, ILog auditLog)
    {
        private static readonly TimeSpan writeTimeout = TimeSpan.FromSeconds(10);

        public async Task RecordAsync(UploadScanSubject subject, UploadScanVerdict verdict,
            UploadScanProvider provider, long? sizeBytes, string? sha256, TimeSpan elapsed)
        {
            var milliseconds = (int)Math.Min(elapsed.TotalMilliseconds, int.MaxValue);

            if (auditLog.IsInfoEnabled)
            {
                auditLog.Info(
                    $"area=UploadScan op=Refuse source={(short)subject.Source} outcome={(short)verdict.Outcome} " +
                    $"provider={(short)provider} tenant={subject.TenantRegistryId?.ToString() ?? "-"} " +
                    $"actor={subject.UserName ?? "-"} bytes={sizeBytes?.ToString() ?? "-"} sha256={sha256 ?? "-"} " +
                    $"ms={milliseconds} signature={verdict.Signature ?? "-"}");
            }

            try
            {
                using var timeout = new CancellationTokenSource(writeTimeout);

                await writer.WriteAsync(new UploadScanEvent
                {
                    Guid = Guid.NewGuid(),
                    CreatedDate = DateTime.UtcNow,
                    TenantRegistryId = subject.TenantRegistryId,
                    CreatedUser = subject.UserName,
                    SourceId = (short)subject.Source,
                    OutcomeId = (short)verdict.Outcome,
                    ProviderId = (short)provider,
                    SignatureName = verdict.Signature,
                    ContentSha256 = sha256,
                    SizeBytes = sizeBytes,
                    Extension = subject.Extension,
                    DurationMilliseconds = milliseconds,
                    Instance = Dns.GetHostName()
                }, timeout.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error("UploadScan: the refusal could not be recorded.", ex);
            }
        }
    }
}