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

using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;

namespace Jube.Engine.Sanctions
{
    internal static class SanctionFileScan
    {
        public static async Task<FileStream> OpenCleanAsync(IUploadScanGate gate, string path, CancellationToken token)
        {
            var file = File.OpenRead(path);

            try
            {
                await gate.EnsureCleanAsync(
                    new UploadScanSubject(UploadScanSource.SanctionDirectory, fileName: Path.GetFileName(path)), file,
                    file.Length, token).ConfigureAwait(false);

                return file;
            }
            catch
            {
                await file.DisposeAsync().ConfigureAwait(false);

                throw;
            }
        }

        public static Task EnsureDownloadCleanAsync(IUploadScanGate gate, Stream content, CancellationToken token)
        {
            return gate.EnsureCleanAsync(new UploadScanSubject(UploadScanSource.SanctionDownload), content,
                content.Length - content.Position, token);
        }
    }
}
