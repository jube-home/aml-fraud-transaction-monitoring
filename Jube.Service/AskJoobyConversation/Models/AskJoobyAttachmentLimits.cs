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

namespace Jube.Service.AskJoobyConversation.Models
{
    public static class AskJoobyAttachmentLimits
    {
        public const long TextFileBytes = 10 * 1024 * 1024;

        public const long PdfBytes = 10 * 1024 * 1024;

        public const long ImageBytes = 5 * 1024 * 1024;

        public const long ImagePixels = 40_000_000;

        public const int FilesPerMessage = 5;

        public const int ImagesPerMessage = 6;

        public const int PdfPages = 50;

        public const int PdfCharacters = 400_000;

        public const int PdfImages = 8;

        public const int PdfImageBytes = 2 * 1024 * 1024;

        public const long PdfImagePixels = 16_000_000;

        public const int PdfConcurrentExtractions = 2;

        public const long ConversationBytes = 50 * 1024 * 1024;

        public static readonly TimeSpan PdfExtractionTime = TimeSpan.FromSeconds(20);

        public static readonly TimeSpan PdfSlotWait = TimeSpan.FromSeconds(5);
    }
}
