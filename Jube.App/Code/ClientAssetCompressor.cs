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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Jube.App.Code.Models;
using log4net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace Jube.App.Code
{
    public sealed partial class ClientAssetCompressor(IWebHostEnvironment webHostEnvironment, ILog log, bool enabled)
    {
        public const string Brotli = "br";
        public const string Gzip = "gzip";

        private const int MinimumLength = 1024;

        private static readonly HashSet<string> extensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".js", ".mjs", ".css", ".svg", ".json", ".txt", ".xml", ".map", ".ttf", ".eot", ".wasm"
        };

        private static readonly string[] unserved = ["index.html", ClientBuildId.FileName];

        private readonly ConcurrentDictionary<string, ClientAssetVariant> variants = new(StringComparer.Ordinal);

        public bool Enabled => enabled;

        public int Count => variants.Count;

        public bool TryGet(string path, string encoding, out ClientAssetVariant variant)
        {
            return variants.TryGetValue(encoding + ":" + path, out variant);
        }

        public async Task CompressAsync()
        {
            if (!enabled)
            {
                return;
            }

            var webRoot = webHostEnvironment.WebRootFileProvider;
            var files = 0;

            foreach (var (path, file) in Enumerate(webRoot, string.Empty))
            {
                if (!path.StartsWith("assets/", StringComparison.Ordinal)
                    || unserved.Contains(path, StringComparer.OrdinalIgnoreCase)
                    || !SafePath().IsMatch(path)
                    || !extensions.Contains(Path.GetExtension(path))
                    || file.Length < MinimumLength)
                {
                    continue;
                }

                byte[] source;

                await using (var stream = file.CreateReadStream())
                {
                    using var memory = new MemoryStream();

                    await stream.CopyToAsync(memory).ConfigureAwait(false);

                    source = memory.ToArray();
                }

                var brotli = Task.Run(() => Compress(source, Brotli));
                var gzip = Task.Run(() => Compress(source, Gzip));

                var modified = file.LastModified;

                variants[Brotli + ":" + path] = Build(await brotli.ConfigureAwait(false), Brotli, modified);
                variants[Gzip + ":" + path] = Build(await gzip.ConfigureAwait(false), Gzip, modified);

                files++;
            }

            if (log.IsInfoEnabled)
            {
                log.Info($"Client assets: compressed {files} file(s) once into brotli and gzip variants.");
            }
        }

        private static ClientAssetVariant Build(byte[] bytes, string encoding, DateTimeOffset modified)
        {
            var tag = "\"" + Convert.ToHexString(SHA256.HashData(bytes))[..16].ToLowerInvariant() + "-" + encoding +
                      "\"";

            return new ClientAssetVariant(bytes, tag, modified);
        }

        private static byte[] Compress(byte[] source, string encoding)
        {
            using var output = new MemoryStream();

            using (Stream compressor = encoding == Brotli
                       ? new BrotliStream(output, CompressionLevel.SmallestSize, true)
                       : new GZipStream(output, CompressionLevel.SmallestSize, true))
            {
                compressor.Write(source, 0, source.Length);
            }

            return output.ToArray();
        }

        [GeneratedRegex("^[A-Za-z0-9._/-]+$")]
        private static partial Regex SafePath();

        private static IEnumerable<(string Path, IFileInfo File)> Enumerate(IFileProvider provider, string directory)
        {
            foreach (var entry in provider.GetDirectoryContents(directory))
            {
                var path = directory.Length == 0 ? entry.Name : directory + "/" + entry.Name;

                if (entry.IsDirectory)
                {
                    foreach (var child in Enumerate(provider, path))
                    {
                        yield return child;
                    }
                }
                else
                {
                    yield return (path, entry);
                }
            }
        }
    }
}