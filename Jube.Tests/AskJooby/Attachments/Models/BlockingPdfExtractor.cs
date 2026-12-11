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
using Jube.Service.AskJoobyConversation.Pdf.Interfaces;
using Jube.Service.AskJoobyConversation.Pdf.Models;

namespace Jube.Test.AskJooby.Attachments.Models
{
    internal sealed class BlockingPdfExtractor : IAskJoobyPdfExtractor
    {
        private readonly SemaphoreSlim release = new(0);

        public async Task<AskJoobyPdfExtraction> ExtractAsync(byte[] content, bool includeImages,
            CancellationToken token)
        {
            await release.WaitAsync(CancellationToken.None);
            release.Release();

            return new AskJoobyPdfExtraction("done", [], 1, false);
        }

        public void Release()
        {
            release.Release();
        }
    }
}
