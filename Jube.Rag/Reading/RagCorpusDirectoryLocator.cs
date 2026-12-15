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

namespace Jube.Rag.Reading
{
    public static class RagCorpusDirectoryLocator
    {
        public const string ImageDirectoryName = "Rag";

        public const string CorpusDirectoryName = "Corpus";

        public static string Resolve(string? configured, string applicationDirectory)
        {
            if (!string.IsNullOrWhiteSpace(configured))
            {
                return Path.GetFullPath(configured, applicationDirectory);
            }

            var beside = Path.Combine(applicationDirectory, ImageDirectoryName, CorpusDirectoryName);

            if (Directory.Exists(beside))
            {
                return beside;
            }

            for (var directory = new DirectoryInfo(applicationDirectory);
                 directory is not null;
                 directory = directory.Parent)
            {
                var candidate = Path.Combine(directory.FullName, "Jube.App", ImageDirectoryName, CorpusDirectoryName);

                if (Directory.Exists(candidate))
                {
                    return candidate;
                }
            }

            return beside;
        }
    }
}