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
    public sealed record UploadScanSubject
    {
        private const int MaximumExtensionLength = 16;

        public UploadScanSubject(UploadScanSource source, int? tenantRegistryId = null, string? userName = null,
            string? fileName = null)
        {
            Source = source;
            TenantRegistryId = tenantRegistryId;
            UserName = userName;
            Extension = ExtensionOf(fileName);
        }

        public UploadScanSource Source { get; }

        public int? TenantRegistryId { get; }

        public string? UserName { get; }

        public string? Extension { get; }

        private static string? ExtensionOf(string? fileName)
        {
            var dot = fileName?.LastIndexOf('.') ?? -1;

            if (dot < 0)
            {
                return null;
            }

            var extension = fileName![dot..].ToLowerInvariant();

            return extension.Length is > 1 and <= MaximumExtensionLength
                   && extension.Skip(1).All(char.IsAsciiLetterOrDigit)
                ? extension
                : null;
        }
    }
}
