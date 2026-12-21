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
using System.Linq;
using System.Text.RegularExpressions;
using Jube.Rag.Reading;
using Jube.Rag.Reading.Exceptions;

namespace Jube.App.AgentHierarchy
{
    public static partial class RepositoryCounts
    {
        [GeneratedRegex(@"\S*[\p{L}\p{N}]\S*")]
        private static partial Regex Word();

        public static int? DocumentationWords(string repositoryRoot)
        {
            var directory = Path.Combine(repositoryRoot, "docs");

            return !Directory.Exists(directory)
                ? null
                : Directory.EnumerateFiles(directory, "*.md", SearchOption.AllDirectories)
                    .Sum(path => Word().Count(File.ReadAllText(path)));
        }

        public static int? SearchChunks(string repositoryRoot)
        {
            try
            {
                return RagCorpusReader.Load(Path.Combine(repositoryRoot, "Jube.App", "Rag", "Corpus")).Entries.Count;
            }
            catch (RagCorpusException)
            {
                return null;
            }
        }
    }
}
