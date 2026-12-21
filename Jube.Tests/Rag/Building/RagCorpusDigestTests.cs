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
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Building;
using Xunit;

namespace Jube.Test.Rag.Building
{
    [Trait("Category", "Unit")]
    public sealed class RagCorpusDigestTests
    {
        private static string Digest(RagCorpusSandbox sandbox)
        {
            return RagCorpusDigest.Compute(sandbox.CorpusDirectory);
        }

        [Fact]
        public async Task TheDigestDoesNotChangeWhenFilesAreOnlyTouchedAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            await sandbox.BuildAsync();
            var before = Digest(sandbox);

            foreach (var file in Directory.EnumerateFiles(sandbox.CorpusDirectory, "*", SearchOption.AllDirectories))
            {
                File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-3));
            }

            Digest(sandbox).Should().Be(before);
        }

        [Fact]
        public async Task TheDigestChangesWhenAChunkIsEmbeddedAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            await sandbox.BuildAsync();
            var before = Digest(sandbox);

            sandbox.WriteBackAll();

            Digest(sandbox).Should().NotBe(before);
        }

        [Fact]
        public async Task TheDigestChangesWhenAChunkIsAddedAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            await sandbox.BuildAsync();
            var before = Digest(sandbox);

            sandbox.Write(RagCorpusSandbox.GadgetCode, RagCorpusSandbox.Gadget.Replace("        }\n    }",
                "        }\n\n        public int Extra()\n        {\n            return 1;\n        }\n    }"));
            await sandbox.BuildAsync();

            Digest(sandbox).Should().NotBe(before);
        }

        [Fact]
        public async Task TheDigestChangesWhenASourceIsRemovedAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            await sandbox.BuildAsync();
            var before = Digest(sandbox);

            sandbox.Delete(RagCorpusSandbox.OtherDocument);
            await sandbox.BuildAsync();

            Digest(sandbox).Should().NotBe(before);
        }

        [Fact]
        public async Task TheDigestChangesWhenEveryLineOfAFileMovesByOneAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            await sandbox.BuildAsync();
            var before = Digest(sandbox);

            sandbox.Write(RagCorpusSandbox.WidgetCode, "\n" + RagCorpusSandbox.Widget);
            await sandbox.BuildAsync();

            Digest(sandbox).Should().NotBe(before);
        }

        [Fact]
        public async Task TheDigestChangesWhenAChunkIsReParentedAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            await sandbox.BuildAsync();
            var before = Digest(sandbox);

            var file = sandbox.Read(RagCorpusSandbox.WidgetCode);
            var child = file.Rows.First(r => r.ParentHash != null);
            child.ParentHash = new string('f', 32);
            await File.WriteAllBytesAsync(sandbox.PathOf(RagCorpusSandbox.WidgetCode), RagCorpusCodec.WriteFile(file));

            Digest(sandbox).Should().NotBe(before);
        }

        [Fact]
        public async Task TheDigestIgnoresFilesThatAreNotCorpusFilesAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            await sandbox.BuildAsync();
            var before = Digest(sandbox);

            await File.WriteAllTextAsync(Path.Combine(sandbox.CorpusDirectory, "docs", "NOTES.txt"),
                "not a corpus file");
            File.WriteAllBytes(sandbox.PathOf(RagCorpusSandbox.WidgetCode) + ".0123.tmp", [1, 2, 3]);

            Digest(sandbox).Should().Be(before);
        }

        [Fact]
        public async Task TheDigestChangesWhenACorpusFileIsMovedToAnotherPathAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            await sandbox.BuildAsync();
            var before = Digest(sandbox);

            File.Move(sandbox.PathOf(RagCorpusSandbox.OtherDocument),
                Path.Combine(sandbox.CorpusDirectory, "docs", "Moved.md.msgpack"));

            Digest(sandbox).Should().NotBe(before);
        }

        [Fact]
        public void TheDigestOfAMissingOrEmptyCorpusIsStable()
        {
            var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

            RagCorpusDigest.Compute(missing).Should().Be(RagCorpusDigest.Compute(missing)).And.HaveLength(64);
        }
    }
}