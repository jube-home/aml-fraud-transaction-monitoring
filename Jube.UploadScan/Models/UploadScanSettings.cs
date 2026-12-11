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

namespace Jube.UploadScan.Models
{
    public sealed class UploadScanSettings
    {
        public static UploadScanSettings Off { get; } = new();

        public bool Enabled { get; init; }

        public string? InvalidReason { get; init; }

        public UploadScanProvider Provider { get; init; } = UploadScanProvider.ClamAv;

        public string Host { get; init; } = string.Empty;

        public int Port { get; init; }

        public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(60);

        public TimeSpan ConnectTimeout { get; init; } = TimeSpan.FromSeconds(3);

        public long MaxBytes { get; init; } = 26_214_400;

        public int MaxConcurrent { get; init; } = 4;

        public bool Tls { get; init; }

        public string? TlsCaFile { get; init; }

        public string? TlsServerName { get; init; }

        public string? TlsClientCertificateFile { get; init; }

        public string? TlsClientCertificatePassword { get; init; }

        public string IcapService { get; init; } = "avscan";

        public string IcapMethod { get; init; } = "RESPMOD";

        public string? IcapHeaderName { get; init; }

        public string? IcapHeaderValue { get; init; }
    }
}
