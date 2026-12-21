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
using System.Threading;
using System.Threading.Tasks;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;

namespace Jube.Test.UploadScan.Models
{
    public sealed class StubUploadScanner(Func<CancellationToken, Task<UploadScanVerdict>>? respond = null)
        : IUploadScanner
    {
        private int calls;

        public int Calls => calls;

        public async Task<UploadScanVerdict> ScanAsync(Stream content, long length, string? extension,
            UploadScanSettings settings, CancellationToken token)
        {
            Interlocked.Increment(ref calls);
            await content.CopyToAsync(Stream.Null, token);

            return await RespondAsync(token);
        }

        public Task<UploadScanVerdict> ProbeAsync(UploadScanSettings settings, CancellationToken token)
        {
            Interlocked.Increment(ref calls);

            return RespondAsync(token);
        }

        private Task<UploadScanVerdict> RespondAsync(CancellationToken token)
        {
            return respond?.Invoke(token) ?? Task.FromResult(new UploadScanVerdict(UploadScanOutcome.Clean));
        }
    }
}