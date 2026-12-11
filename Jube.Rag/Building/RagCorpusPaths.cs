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

using System.Security.Cryptography;
using System.Text;

namespace Jube.Rag.Building
{
    public static class RagCorpusPaths
    {
        public const string FileExtension = ".msgpack";

        public const string TemporaryFileExtension = ".tmp";

        public const int ShortenAbove = 150;

        public const int ShortenedPrefix = 120;

        public static string DirectoryFor(string sourcePath)
        {
            if (sourcePath.Length <= ShortenAbove)
            {
                return sourcePath;
            }

            var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sourcePath)))[..8];

            return string.Concat(sourcePath.AsSpan(0, ShortenedPrefix), "~", digest);
        }

        public static string FileFor(string sourcePath)
        {
            return DirectoryFor(sourcePath) + FileExtension;
        }

        public static bool IsHash(string value)
        {
            return value.Length == 32 && value.All(char.IsAsciiHexDigitLower);
        }

        public static bool IsCorpusFileName(string name)
        {
            return name.EndsWith(FileExtension, StringComparison.Ordinal);
        }

        public static bool IsManaged(string name)
        {
            return IsCorpusFileName(name) || name.EndsWith(TemporaryFileExtension, StringComparison.Ordinal);
        }
    }
}
