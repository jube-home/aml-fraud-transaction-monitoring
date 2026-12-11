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

namespace Jube.Service.AskJoobyConversation.Pdf
{
    public sealed class AskJoobyPdfDecodeBudget(long perStreamBytes, long perImageBytes, long totalBytes)
    {
        public const long DefaultPerStreamBytes = 8 * 1024 * 1024;

        public const long DefaultPerImageBytes = 48 * 1024 * 1024;

        public const long DefaultTotalBytes = 160 * 1024 * 1024;

        private long spent;

        public bool Exceeded { get; private set; }

        public long StreamLimit(bool image)
        {
            return Math.Min(image ? perImageBytes : perStreamBytes, Math.Max(0, totalBytes - spent));
        }

        public void Spend(long bytes)
        {
            spent += bytes;
        }

        public void Refuse()
        {
            Exceeded = true;
        }
    }
}
