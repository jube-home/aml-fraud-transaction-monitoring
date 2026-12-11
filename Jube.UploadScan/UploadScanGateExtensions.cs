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

using System.Runtime.InteropServices;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;

namespace Jube.UploadScan
{
    public static class UploadScanGateExtensions
    {
        public static async Task EnsureCleanAsync(this IUploadScanGate gate, UploadScanSubject subject,
            ReadOnlyMemory<byte> content, CancellationToken token)
        {
            var segment = MemoryMarshal.TryGetArray(content, out var found)
                ? found
                : new ArraySegment<byte>(content.ToArray());

            using var stream = new MemoryStream(segment.Array ?? [], segment.Offset, segment.Count, false);

            await gate.EnsureCleanAsync(subject, stream, content.Length, token).ConfigureAwait(false);
        }
    }
}
