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

using System.Text;
using Jube.Schema.Rendering;
using Jube.Schema.Rendering.Models;
using Jube.Schema.Writing.Exceptions;
using Jube.Schema.Writing.Models;

namespace Jube.Schema.Writing
{
    public static class SchemaPageWriter
    {
        private static readonly UTF8Encoding utf8 = new(false);

        public static SchemaWriteReport Write(string root, IReadOnlyList<GeneratedPage> pages,
            CancellationToken cancellationToken)
        {
            var written = new List<string>();
            var unchanged = 0;

            foreach (var page in pages)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var path = FullPath(root, page.Path);
                var bytes = utf8.GetBytes(page.Content);

                if (File.Exists(path))
                {
                    var existing = File.ReadAllBytes(path);

                    if (existing.AsSpan().SequenceEqual(bytes))
                    {
                        unchanged++;

                        continue;
                    }

                    if (!FrontMatter.IsOwned(utf8.GetString(existing)))
                    {
                        throw new SchemaPageOwnershipException(
                            $"{page.Path} exists and is not marked {FrontMatter.OwnershipKey}: {FrontMatter.OwnershipValue}, " +
                            "so it is a hand-written page and will not be overwritten. Move it or rename it.");
                    }
                }

                Directory.CreateDirectory(Path.GetDirectoryName(path)!);

                File.WriteAllBytes(path, bytes);

                written.Add(page.Path);
            }

            var deleted = new List<string>();
            var kept = new List<string>();
            var wanted = pages.Select(p => p.Path).ToHashSet(StringComparer.Ordinal);

            foreach (var existing in ExistingPages(root))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (wanted.Contains(existing))
                {
                    continue;
                }

                if (FrontMatter.IsOwned(File.ReadAllText(FullPath(root, existing), utf8)))
                {
                    File.Delete(FullPath(root, existing));

                    deleted.Add(existing);
                }
                else
                {
                    kept.Add(existing);
                }
            }

            RemoveEmptyDirectories(Path.Combine(root, PagePath.Root.Replace('/', Path.DirectorySeparatorChar)));

            return new SchemaWriteReport(written, deleted, unchanged, kept);
        }

        public static IReadOnlyList<string> Stale(string root, IReadOnlyList<GeneratedPage> pages)
        {
            var stale = new List<string>();
            var wanted = pages.Select(p => p.Path).ToHashSet(StringComparer.Ordinal);

            stale.AddRange(
                from page in pages
                let path = FullPath(root, page.Path)
                where !File.Exists(path) || !File.ReadAllBytes(path).AsSpan().SequenceEqual(utf8.GetBytes(page.Content))
                select page.Path);

            stale.AddRange(ExistingPages(root).Where(existing =>
                !wanted.Contains(existing) && FrontMatter.IsOwned(File.ReadAllText(FullPath(root, existing), utf8))));

            return [.. stale.OrderBy(s => s, StringComparer.Ordinal)];
        }

        public static IReadOnlyList<string> ExistingPages(string root)
        {
            var directory = Path.Combine(root, PagePath.Root.Replace('/', Path.DirectorySeparatorChar));

            return !Directory.Exists(directory)
                ? []
                :
                [
                    .. Directory.EnumerateFiles(directory, "*.md", SearchOption.AllDirectories)
                        .Select(f => Path.GetRelativePath(root, f).Replace(Path.DirectorySeparatorChar, '/'))
                        .OrderBy(f => f, StringComparer.Ordinal)
                ];
        }

        private static string FullPath(string root, string relative)
        {
            return Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        }

        private static void RemoveEmptyDirectories(string directory)
        {
            if (!Directory.Exists(directory))
            {
                return;
            }

            foreach (var child in Directory.GetDirectories(directory))
            {
                RemoveEmptyDirectories(child);

                if (!Directory.EnumerateFileSystemEntries(child).Any())
                {
                    Directory.Delete(child);
                }
            }
        }
    }
}