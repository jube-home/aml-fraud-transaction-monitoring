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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Building;
using Xunit;

namespace Jube.Test.Rag.Building
{
    [Trait("Category", "Unit")]
    public sealed class RagCorpusLockTests
    {
        [Fact]
        public async Task TwoBuildsStartedTogetherOverOneCorpusBothSucceedAndLeaveExactlyTheCorpusOfOneBuildAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            using var reference = new RagCorpusSandbox();

            await reference.BuildAsync();

            // ReSharper disable once AccessToDisposedClosure
            var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => sandbox.BuildAsync())));

            results.Count(r => r.Wrote).Should().Be(1);

            var left = sandbox.Files();
            var right = reference.Files();
            left.Keys.Order().Should().Equal(right.Keys.Order());

            foreach (var (path, content) in left)
            {
                content.Bytes.Should().Equal(right[path].Bytes, path);
            }

            left.Keys.Should().NotContain(k => k.EndsWith(".tmp", StringComparison.Ordinal));
        }

        [Fact]
        public async Task ABuildWaitsForTheLockAndGivesUpWithAnErrorWhenItIsNotReleasedInTimeAsync()
        {
            using var sandbox = new RagCorpusSandbox();
            var options = sandbox.Options();

            using (await RagCorpusLock.AcquireAsync(sandbox.CorpusDirectory, TimeSpan.FromSeconds(5),
                       CancellationToken.None))
            {
                var impatient = new Jube.Rag.Building.Models.RagCorpusOptions
                {
                    CorpusDirectory = options.CorpusDirectory,
                    Chunking = options.Chunking,
                    Dimensions = 8,
                    LockTimeout = TimeSpan.FromMilliseconds(400)
                };

                // ReSharper disable once AccessToDisposedClosure
                Func<Task> run = () => sandbox.BuildAsync(impatient);

                await run.Should().ThrowAsync<IOException>();
                Directory.Exists(sandbox.CorpusDirectory).Should().BeFalse();
            }

            var report = await sandbox.BuildAsync();

            report.Wrote.Should().BeTrue();
        }

        [Fact]
        public async Task CheckingDoesNotWaitForTheLockBecauseItWritesNothingAsync()
        {
            using var sandbox = new RagCorpusSandbox();

            using (await RagCorpusLock.AcquireAsync(sandbox.CorpusDirectory, TimeSpan.FromSeconds(5),
                       CancellationToken.None))
            {
                var report = await sandbox.BuildAsync(sandbox.Options(check: true));

                report.IsStale.Should().BeTrue();
            }
        }

        [Fact]
        public void TheLockFileLivesInTheTemporaryDirectoryAndDiffersForEachCorpus()
        {
            var first = RagCorpusLock.PathFor("/a/Jube.App/Rag/Corpus");
            var second = RagCorpusLock.PathFor("/b/Jube.App/Rag/Corpus");

            first.Should().NotBe(second);
            Path.GetDirectoryName(first).Should().Be(Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar));
            RagCorpusLock.PathFor("/a/Jube.App/Rag/Corpus/").Should().Be(first);
        }
    }
}