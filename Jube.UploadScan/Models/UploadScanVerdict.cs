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

namespace Jube.UploadScan.Models
{
    public sealed record UploadScanVerdict
    {
        private const int MaximumSignatureLength = 128;

        public UploadScanVerdict(UploadScanOutcome outcome, string? signature = null)
        {
            Outcome = outcome;
            Signature = Clean(signature);
        }

        public UploadScanOutcome Outcome { get; }

        public string? Signature { get; }

        private static string? Clean(string? signature)
        {
            if (signature is null)
            {
                return null;
            }

            var cleaned = new string(signature.Where(c => !char.IsControl(c)).ToArray()).Trim();

            if (cleaned.Length > MaximumSignatureLength)
            {
                cleaned = cleaned[..MaximumSignatureLength];
            }

            return cleaned.Length == 0 ? null : cleaned;
        }
    }
}
