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
    public sealed class RagCorpusLock : IDisposable
    {
        private readonly FileStream stream;

        private RagCorpusLock(FileStream stream)
        {
            this.stream = stream;
        }

        public static string PathFor(string corpusDirectory)
        {
            var full = Path.GetFullPath(corpusDirectory).TrimEnd(Path.DirectorySeparatorChar);
            var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(full)))[..16];

            return Path.Combine(Path.GetTempPath(), $"jube-rag-corpus-{digest}.lock");
        }

        public static async Task<RagCorpusLock> AcquireAsync(string corpusDirectory, TimeSpan timeout,
            CancellationToken cancellationToken)
        {
            var path = PathFor(corpusDirectory);
            var deadline = DateTime.UtcNow + timeout;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    return new RagCorpusLock(new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite,
                        FileShare.None, 1, FileOptions.DeleteOnClose));
                }
                catch (IOException) when (DateTime.UtcNow < deadline)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(250), cancellationToken);
                }
            }
        }

        public void Dispose()
        {
            stream.Dispose();
        }
    }
}
