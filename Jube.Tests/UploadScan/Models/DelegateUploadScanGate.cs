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
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Jube.UploadScan.Exceptions;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;

namespace Jube.Test.UploadScan.Models
{
    public sealed class DelegateUploadScanGate(Func<UploadScanSubject, byte[], UploadScanOutcome>? verdict = null)
        : IUploadScanGate
    {
        public List<(UploadScanSubject Subject, byte[] Content)> Requests { get; } = [];

        public bool Enabled => true;

        public async Task EnsureCleanAsync(UploadScanSubject subject, Stream content, long length,
            CancellationToken token)
        {
            var start = content.Position;
            using var copy = new MemoryStream();
            await content.CopyToAsync(copy, token);
            content.Position = start;

            var bytes = copy.ToArray();
            Requests.Add((subject, bytes));

            var outcome = verdict?.Invoke(subject, bytes) ?? UploadScanOutcome.Clean;

            if (outcome != UploadScanOutcome.Clean)
            {
                throw new UploadScanRefusedException(outcome);
            }
        }
    }
}