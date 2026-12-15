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

using System.IO.Enumeration;
using Jube.Rag.Building.Legacy;

namespace Jube.Rag.Building
{
    public static class RagCorpusFiles
    {
        public static void WriteAtomic(string path, byte[] bytes)
        {
            var temporary = path + "." + Guid.NewGuid().ToString("N") + RagCorpusPaths.TemporaryFileExtension;

            File.WriteAllBytes(temporary, bytes);
            File.Move(temporary, path, true);
        }

        public static IReadOnlyDictionary<string, HashSet<string>> Snapshot(string corpusDirectory)
        {
            var directories = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            if (!Directory.Exists(corpusDirectory))
            {
                return directories;
            }

            var rootLength = corpusDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Length;

            var entries = new FileSystemEnumerable<(string Directory, string Name)>(
                corpusDirectory,
                (ref entry) =>
                {
                    var directory = entry.Directory.Length <= rootLength + 1
                        ? ""
                        : entry.Directory[(rootLength + 1)..].ToString();

                    return (directory.Replace('\\', '/'), entry.FileName.ToString());
                },
                new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true })
            {
                ShouldIncludePredicate = (ref entry) => !entry.IsDirectory
            };

            foreach (var (directory, name) in entries)
            {
                if (!directories.TryGetValue(directory, out var names))
                {
                    names = new HashSet<string>(StringComparer.Ordinal);
                    directories[directory] = names;
                }

                names.Add(name);
            }

            return directories;
        }

        public static HashSet<string> CorpusFiles(IReadOnlyDictionary<string, HashSet<string>> snapshot)
        {
            var files = new HashSet<string>(StringComparer.Ordinal);

            foreach (var (directory, names) in snapshot)
            {
                if (RagLegacyCorpus.IsLegacyDirectory(names))
                {
                    continue;
                }

                foreach (var name in names.Where(RagCorpusPaths.IsCorpusFileName))
                {
                    files.Add(directory.Length == 0 ? name : directory + "/" + name);
                }
            }

            return files;
        }

        public static void PruneEmptyDirectories(string corpusDirectory, string directory)
        {
            var root = Path.GetFullPath(corpusDirectory).TrimEnd(Path.DirectorySeparatorChar);
            var current = Path.GetFullPath(Path.Combine(corpusDirectory, directory))
                .TrimEnd(Path.DirectorySeparatorChar);

            while (current.Length > root.Length && current.StartsWith(root, StringComparison.Ordinal)
                                                && Directory.Exists(current)
                                                && !Directory.EnumerateFileSystemEntries(current).Any())
            {
                try
                {
                    Directory.Delete(current);
                }
                catch (IOException)
                {
                    return;
                }

                current = Path.GetDirectoryName(current)!;
            }
        }
    }
}