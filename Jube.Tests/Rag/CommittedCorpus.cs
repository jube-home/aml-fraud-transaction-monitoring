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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Jube.Rag.Reading;

namespace Jube.Test.Rag
{
    public static class CommittedCorpus
    {
        private static readonly Lazy<Dictionary<string, string?>> sourceFileByHash = new(Load);

        public static IReadOnlyDictionary<string, string?> SourceFileByHash => sourceFileByHash.Value;

        public static string RepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "Jube.Rag")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
        }

        private static Dictionary<string, string?> Load()
        {
            var snapshot = RagCorpusReader.Load(Path.Combine(RepositoryRoot(), "Jube.App", "Rag", "Corpus"));

            return snapshot.Entries.ToDictionary(e => e.Hash, string? (e) => e.SourceFile, StringComparer.Ordinal);
        }
    }
}
