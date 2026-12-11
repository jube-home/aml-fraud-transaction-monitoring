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
using Jube.UploadScan.Models;

namespace Jube.Test.UploadScan.Models
{
    public static class UploadScanTestSettings
    {
        public static UploadScanSettings For(int port, UploadScanProvider provider = UploadScanProvider.ClamAv,
            TimeSpan? timeout = null, long maxBytes = 26_214_400, int maxConcurrent = 4, string? headerName = null,
            string? headerValue = null, string method = "RESPMOD")
        {
            return new UploadScanSettings
            {
                Enabled = true,
                Provider = provider,
                Host = "127.0.0.1",
                Port = port,
                Timeout = timeout ?? TimeSpan.FromMinutes(2),
                ConnectTimeout = TimeSpan.FromMinutes(1),
                MaxBytes = maxBytes,
                MaxConcurrent = maxConcurrent,
                IcapHeaderName = headerName,
                IcapHeaderValue = headerValue,
                IcapMethod = method
            };
        }
    }
}
