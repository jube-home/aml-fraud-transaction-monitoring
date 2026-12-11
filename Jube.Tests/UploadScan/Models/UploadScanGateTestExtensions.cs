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

using System.Threading;
using System.Threading.Tasks;
using Jube.UploadScan;
using Jube.UploadScan.Exceptions;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;

namespace Jube.Test.UploadScan.Models
{
    public static class UploadScanGateTestExtensions
    {
        public static async Task<UploadScanOutcome> RefusalAsync(this IUploadScanGate gate, byte[] content,
            string fileName = "file.bin", CancellationToken token = default)
        {
            try
            {
                await gate.EnsureCleanAsync(
                    new UploadScanSubject(UploadScanSource.CaseFile, 7, "someone", fileName), content, token);

                return UploadScanOutcome.Clean;
            }
            catch (UploadScanRefusedException ex)
            {
                return ex.Outcome;
            }
        }
    }
}
