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

using Jube.Rag.Chunking.Models;

namespace Jube.Rag.Scanning
{
    public static class SourceFileScanner
    {
        public static readonly string[] CodeExtensions = [".cs"];

        public static readonly string[] DocExtensions = [".md", ".markdown"];

        public static readonly string[] YamlExtensions = [".yml", ".yaml"];

        private static readonly string[] binaryExtensions =
        [
            ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".ico", ".svgz", ".webp", ".pdf",
            ".zip", ".gz", ".tgz", ".bz2", ".xz", ".7z", ".tar", ".jar",
            ".dll", ".exe", ".so", ".dylib", ".pdb", ".bin", ".dat", ".db",
            ".woff", ".woff2", ".ttf", ".eot", ".otf", ".mp4", ".mp3", ".wav"
        ];

        public static IReadOnlyList<string> FindSourceFiles(string root, ChunkingOptions options,
            CancellationToken cancellationToken)
        {
            var found = new List<(string RelativePath, string FullPath)>();
            var stack = new Stack<string>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var dir = stack.Pop();

                IEnumerable<string> subDirs;
                IEnumerable<string> files;
                try
                {
                    subDirs = Directory.EnumerateDirectories(dir);
                    files = Directory.EnumerateFiles(dir);
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }

                foreach (var sub in subDirs)
                {
                    var name = Path.GetFileName(sub);

                    if (name.StartsWith('.'))
                    {
                        continue;
                    }

                    if (!options.IsExcludedDirectory(name) && !options.IsExcludedRelativeDirectory(
                            Path.GetRelativePath(root, sub).Replace('\\', '/')))
                    {
                        stack.Push(sub);
                    }
                }

                found.AddRange(
                    from file in files
                    let ext = Path.GetExtension(file)
                    let isCode = CodeExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase)
                    let relativePath = Path.GetRelativePath(root, file).Replace('\\', '/')
                    where isCode
                          || (options.IncludeDocumentation &&
                              DocExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
                          || YamlExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase)
                          || (options.IsInfrastructurePath(relativePath) &&
                              !binaryExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
                    where !isCode || options.IncludeGenerated || !options.IsGeneratedFile(Path.GetFileName(file))
                    select (relativePath, file));
            }

            return
            [
                .. found
                    .OrderBy(f => f.RelativePath, StringComparer.Ordinal)
                    .Select(f => f.FullPath)
            ];
        }
    }
}