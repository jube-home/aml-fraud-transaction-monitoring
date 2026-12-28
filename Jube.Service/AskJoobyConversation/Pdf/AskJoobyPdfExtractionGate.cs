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

using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.AskJoobyConversation.Pdf.Exceptions;
using Jube.Service.AskJoobyConversation.Pdf.Interfaces;
using Jube.Service.AskJoobyConversation.Pdf.Models;

namespace Jube.Service.AskJoobyConversation.Pdf
{
    public sealed class AskJoobyPdfExtractionGate(
        IAskJoobyPdfExtractor extractor,
        int concurrency,
        TimeSpan slotWait,
        TimeSpan deadline)
        : IAskJoobyPdfExtractor
    {
        private readonly SemaphoreSlim slots = new(concurrency, concurrency);

        public static AskJoobyPdfExtractionGate Shared { get; } = new(new AskJoobyPdfExtractor(),
            AskJoobyAttachmentLimits.PdfConcurrentExtractions, AskJoobyAttachmentLimits.PdfSlotWait,
            AskJoobyAttachmentLimits.PdfExtractionTime);

        public async Task<AskJoobyPdfExtraction> ExtractAsync(byte[] content, bool includeImages,
            CancellationToken token)
        {
            if (!await slots.WaitAsync(slotWait, token).ConfigureAwait(false))
            {
                throw new AskJoobyPdfRefusedException(AskJoobyPdfRefusal.Busy);
            }

            var cancellation = CancellationTokenSource.CreateLinkedTokenSource(token);

            var work = Task.Run(() => extractor.ExtractAsync(content, includeImages, cancellation.Token),
                CancellationToken.None);

            _ = work.ContinueWith(finished =>
            {
                _ = finished.Exception;
                slots.Release();
                cancellation.Dispose();
            }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);

            try
            {
                return await work.WaitAsync(deadline, token).ConfigureAwait(false);
            }
            catch (TimeoutException ex)
            {
                await CancelBestEffortAsync(cancellation).ConfigureAwait(false);

                throw new AskJoobyPdfRefusedException(AskJoobyPdfRefusal.TimedOut, ex);
            }
        }

        private static async Task CancelBestEffortAsync(CancellationTokenSource cancellation)
        {
            try
            {
                await cancellation.CancelAsync().ConfigureAwait(false);
            }
            // codeql[cs/empty-catch-block]
            catch (ObjectDisposedException)
            {
            }
        }
    }
}